using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Api;
using OrderFlow.Application.Common.Demo;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.Infrastructure.Persistence.Seed;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Security;

public class DemoAccessTests : BaseIntegrationTest
{
    private const string DemoPassword = "Seed#Pass123";

    public DemoAccessTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task DemoLogin_WhenDemoIsOff_ShouldReturn404()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/demo", new { Role = "Customer" },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DemoLogin_ShouldReturnAToken_WithoutChangingTheSharedUserRow()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var demoFactory = CreateDemoFactory();
        var client = demoFactory.CreateClient();
        var before = await FindUserAsync(demoFactory, DemoAccounts.CourierEmail);

        var first = await client.PostAsJsonAsync("/api/v1/auth/demo", new { Role = "Courier" }, ct);
        var second = await client.PostAsJsonAsync("/api/v1/auth/demo", new { Role = "Courier" }, ct);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await second.Content.ReadFromJsonAsync<TokenBody>(ct);
        body!.Token.Should().NotBeNullOrWhiteSpace();

        var after = await FindUserAsync(demoFactory, DemoAccounts.CourierEmail);
        after.ConcurrencyStamp.Should().Be(before.ConcurrencyStamp);
        after.RefreshToken.Should().Be(before.RefreshToken);
    }

    [Fact]
    public async Task DemoLogin_ForAdmin_ShouldReturn400()
    {
        await using var demoFactory = CreateDemoFactory();
        var client = demoFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/demo", new { Role = "Admin" },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PasswordLogin_ForADemoAccount_ShouldBeRefused_WithoutCountingAFailure()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var demoFactory = CreateDemoFactory();
        var client = demoFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { Email = DemoAccounts.CustomerEmail, Password = DemoPassword }, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var user = await FindUserAsync(demoFactory, DemoAccounts.CustomerEmail);
        user.AccessFailedCount.Should().Be(0);
        user.LockoutEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task Register_WhenSignUpIsClosed_ShouldReturn403()
    {
        await using var closedFactory = Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Auth:RegistrationEnabled", "false"));
        var client = closedFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register",
            new { Email = "new.visitor@example.com", Password = "Visitor#Pass123" }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Options_ShouldShowTheSignUpSwitchAndTheSampleAddresses()
    {
        var options = await Client.GetFromJsonAsync<OptionsBody>("/api/v1/auth/options",
            TestContext.Current.CancellationToken);

        options!.RegistrationEnabled.Should().BeTrue();
        options.DemoEnabled.Should().BeFalse();
        options.DemoAddresses.Select(a => a.Address).Should().BeEquivalentTo(DemoAccounts.SampleAddresses.Select(a => a.Address));
    }

    [Fact]
    public async Task ChangeRestaurantName_AsTheDemoOwner_ShouldReturn403()
    {
        ActAs(Guid.NewGuid(), "Owner", DemoAccounts.OwnerEmail);

        var response = await Client.PatchAsJsonAsync($"/api/v1/restaurants/{Guid.NewGuid()}/name", "My name",
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PlaceOrder_AsTheDemoCustomer_ShouldOnlyAcceptASampleAddress()
    {
        var ct = TestContext.Current.CancellationToken;
        var restaurant = new Restaurant(Guid.NewGuid(), "Demo Test Kitchen", "Berlin Test Street 1", 52.50, 13.40);
        restaurant.AddMenuItem("Soup", 5m);
        await SeedAsync(restaurant);
        ActAs(Guid.NewGuid(), "Customer", DemoAccounts.CustomerEmail);
        var sample = DemoAccounts.SampleAddresses[0];

        var ownAddress = await Client.PostAsJsonAsync("/api/v1/orders", OrderBody(restaurant, "My home street 5"), ct);
        var sampleAddress = await Client.PostAsJsonAsync("/api/v1/orders", OrderBody(restaurant, sample.Address), ct);

        ownAddress.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        sampleAddress.IsSuccessStatusCode.Should().BeTrue();
        using var scope = Factory.Services.CreateScope();
        var order = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .CustomerOrders.AsNoTracking().SingleAsync(ct);
        order.CustomerAddress.Should().Be(sample.Address);
        order.CustomerLatitude.Should().Be(sample.Latitude);
        order.CustomerLongitude.Should().Be(sample.Longitude);
    }

    [Fact]
    public async Task RealDemoToken_ShouldBeBlocked_OnARenameButAllowed_OnAnOrdinaryRead()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var demoFactory = CreateDemoFactory().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = "Bearer";
                    options.DefaultChallengeScheme = "Bearer";
                    options.DefaultScheme = "Bearer";
                })));
        var client = demoFactory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/demo", new { Role = "Owner" }, ct);
        var token = (await login.Content.ReadFromJsonAsync<TokenBody>(ct))!.Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var me = await client.GetAsync("/api/v1/auth/me", ct);
        var rename = await client.PatchAsJsonAsync($"/api/v1/restaurants/{Guid.NewGuid()}/name", "My name", ct);

        me.StatusCode.Should().Be(HttpStatusCode.OK);
        rename.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DemoReset_ShouldRemoveOldDemoOrders_AndKeepRecentOnes()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var demoFactory = CreateDemoFactory();
        var customer = await FindUserAsync(demoFactory, DemoAccounts.CustomerEmail);
        var sample = DemoAccounts.SampleAddresses[0];
        var oldOrder = new CustomerOrder(customer.Id, Guid.NewGuid(), "Old", sample.Address, sample.Latitude, sample.Longitude);
        var newOrder = new CustomerOrder(customer.Id, Guid.NewGuid(), "New", sample.Address, sample.Latitude, sample.Longitude);
        using (var scope = demoFactory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.CustomerOrders.AddRange(oldOrder, newOrder);
            db.Entry(oldOrder).Property(o => o.CreatedAt).CurrentValue = DateTime.UtcNow.AddHours(-3);
            await db.SaveChangesAsync(ct);
        }

        var removed = await DatabaseInitializer.ResetDemoDataAsync(demoFactory.Services, ct);

        removed.Should().Be(1);
        using var check = demoFactory.Services.CreateScope();
        var left = await check.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .CustomerOrders.AsNoTracking().Select(o => o.Id).ToListAsync(ct);
        left.Should().ContainSingle().Which.Should().Be(newOrder.Id);
    }

    private WebApplicationFactory<Program> CreateDemoFactory() =>
        Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Seed:DemoData:Enabled", "true");
            builder.UseSetting("Seed:DemoData:Password", DemoPassword);
        });

    private static async Task<AppIdentityUser> FindUserAsync(WebApplicationFactory<Program> factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>().FindByEmailAsync(email);
        user.Should().NotBeNull();
        return user!;
    }

    private static object OrderBody(Restaurant restaurant, string address) => new
    {
        RestaurantId = restaurant.Id,
        CustomerAddress = address,
        CustomerLatitude = 1.0,
        CustomerLongitude = 1.0,
        Items = new[] { new { MenuItemId = restaurant.MenuItems.First().Id, Quantity = 1 } }
    };

    private record TokenBody(string Token, string RefreshToken);

    private record OptionsBody(bool RegistrationEnabled, bool DemoEnabled, List<DemoAddress> DemoAddresses);
}
