using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Domain.Constants;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.Infrastructure.Persistence.Seed;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Seed;

public class DatabaseInitializerTests : BaseIntegrationTest
{
    private const string StrongPassword = "Seed#Pass123";

    public DatabaseInitializerTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Initialize_ShouldCreateAllRoles_SoRegisterWorks()
    {
        var ct = TestContext.Current.CancellationToken;

        await InitializeAsync(new SeedOptions(), ct);

        using (var scope = Factory.Services.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            foreach (var role in Roles.All)
                (await roleManager.RoleExistsAsync(role)).Should().BeTrue($"role {role} must exist in every environment");
        }

        var response = await Client.PostAsJsonAsync("/api/v1/auth/register",
            new { Email = "new.customer@example.com", Password = StrongPassword }, ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Initialize_ShouldCreateTheAdminFromConfig()
    {
        var ct = TestContext.Current.CancellationToken;
        var seed = new SeedOptions { Admin = { Email = "boss@example.com", Password = StrongPassword } };

        await InitializeAsync(seed, ct);

        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var admin = await userManager.FindByEmailAsync("boss@example.com");
        admin.Should().NotBeNull();
        (await userManager.IsInRoleAsync(admin!, Roles.Admin)).Should().BeTrue();
        (await userManager.CheckPasswordAsync(admin!, StrongPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Initialize_WithoutAdminConfig_ShouldNotCreateAnyUser()
    {
        var ct = TestContext.Current.CancellationToken;

        await InitializeAsync(new SeedOptions(), ct);

        (await CountUsersAsync(ct)).Should().Be(0, "there is no default admin with a known password anymore");
    }

    [Fact]
    public async Task Initialize_WithAWeakAdminPassword_ShouldFailLoudly_AndCreateNoUser()
    {
        var ct = TestContext.Current.CancellationToken;
        var seed = new SeedOptions { Admin = { Email = "weak@example.com", Password = "abc" } };

        var act = () => InitializeAsync(seed, ct);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*weak@example.com*");
        (await CountUsersAsync(ct)).Should().Be(0);
    }

    [Fact]
    public async Task Initialize_WithDemoData_ShouldCreateUsersRestaurantsAndCourier_OnlyOnce()
    {
        var ct = TestContext.Current.CancellationToken;
        var seed = new SeedOptions { DemoData = { Enabled = true, Password = StrongPassword } };

        await InitializeAsync(seed, ct);
        await InitializeAsync(seed, ct); 

        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var owner = await userManager.FindByEmailAsync(DatabaseInitializer.DemoOwnerEmail);
        var courier = await userManager.FindByEmailAsync(DatabaseInitializer.DemoCourierEmail);
        var customer = await userManager.FindByEmailAsync(DatabaseInitializer.DemoCustomerEmail);
        (await userManager.IsInRoleAsync(owner!, Roles.Owner)).Should().BeTrue();
        (await userManager.IsInRoleAsync(courier!, Roles.Courier)).Should().BeTrue();
        (await userManager.IsInRoleAsync(customer!, Roles.Customer)).Should().BeTrue();

        var restaurants = await dbContext.Restaurants.Include(r => r.MenuItems).ToListAsync(ct);
        restaurants.Should().HaveCount(DemoRestaurants.All.Count).And.OnlyContain(r => r.OwnerUserId == owner!.Id);
        restaurants.Should().OnlyContain(r => r.MenuItems.Count == DemoRestaurants.All.Single(d => d.Name == r.Name).Menu.Count);
        (await dbContext.Couriers.CountAsync(c => c.Id == courier!.Id, ct)).Should().Be(1);
        (await CountUsersAsync(ct)).Should().Be(3);
    }

    [Fact]
    public async Task Initialize_WithDemoData_ShouldAddMissingRestaurants_AndKeepExistingOnes()
    {
        var ct = TestContext.Current.CancellationToken;
        var seed = new SeedOptions { DemoData = { Enabled = true, Password = StrongPassword } };
        await InitializeAsync(seed, ct);

        using (var scope = Factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var sushi = await dbContext.Restaurants.SingleAsync(r => r.Name == "Sushi Mitte", ct);
            dbContext.Restaurants.Remove(sushi);
            var pizza = await dbContext.Restaurants.Include(r => r.MenuItems).SingleAsync(r => r.Name == "Demo Pizza", ct);
            pizza.RemoveMenuItem(pizza.MenuItems.First(m => m.Name == "Tiramisu").Id);
            await dbContext.SaveChangesAsync(ct);
        }

        await InitializeAsync(seed, ct);

        using var checkScope = Factory.Services.CreateScope();
        var db = checkScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var names = await db.Restaurants.Select(r => r.Name).ToListAsync(ct);
        names.Should().BeEquivalentTo(DemoRestaurants.All.Select(d => d.Name), "a missing demo restaurant is added again, once");
        (await db.MenuItems.AnyAsync(m => m.Name == "Tiramisu", ct))
            .Should().BeFalse("a dish the owner removed from an existing restaurant must not come back");
    }

    [Fact]
    public async Task Initialize_WithDemoDataButNoPassword_ShouldSkipDemoData()
    {
        var ct = TestContext.Current.CancellationToken;

        await InitializeAsync(new SeedOptions { DemoData = { Enabled = true } }, ct);

        (await CountUsersAsync(ct)).Should().Be(0);
    }

    private Task InitializeAsync(SeedOptions seed, CancellationToken ct) =>
        DatabaseInitializer.InitializeAsync(Factory.Services, migrateDatabase: false, seed, ct);

    private async Task<int> CountUsersAsync(CancellationToken ct)
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Users.CountAsync(ct);
    }
}
