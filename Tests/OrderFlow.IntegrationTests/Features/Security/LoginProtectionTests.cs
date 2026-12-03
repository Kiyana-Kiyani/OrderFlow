using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Security;

public class LoginProtectionTests : BaseIntegrationTest
{
    private const string Password = "Locked#Pass123";

    public LoginProtectionTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Login_AfterFiveWrongPasswords_ShouldLockTheAccount()
    {
        var ct = TestContext.Current.CancellationToken;
        const string email = "lockout@example.com";
        await CreateUserAsync(email);

        for (var i = 0; i < 5; i++)
            (await LoginAsync(Client, email, "Wrong#Pass999", ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var response = await LoginAsync(Client, email, Password, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_WithAPasswordShorterThan8Characters_ShouldReturn400()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register",
            new { Email = "short.password@example.com", Password = "Abc1234" }, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task AuthEndpoints_ShouldReturn429_WhenCalledTooOften()
    {
        var ct = TestContext.Current.CancellationToken;

        await using var limitedFactory = Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("RateLimiting:Auth:PermitLimit", "3"));
        var client = limitedFactory.CreateClient();

        for (var i = 0; i < 3; i++)
            (await LoginAsync(client, "nobody@example.com", "Wrong#Pass999", ct)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var response = await LoginAsync(client, "nobody@example.com", "Wrong#Pass999", ct);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    private async Task CreateUserAsync(string email)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var result = await userManager.CreateAsync(new AppIdentityUser { Id = Guid.NewGuid(), Email = email, UserName = email }, Password);
        result.Succeeded.Should().BeTrue();
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password, CancellationToken ct) =>
        client.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Password = password }, ct);
}
