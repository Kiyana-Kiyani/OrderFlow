using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Features.Auth.Login;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.IntegrationTests.Fixtures;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Features.Auth;

public class MeEndpointTests : BaseIntegrationTest
{
    public MeEndpointTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Me_ShouldReturnTheUserIdAndAllRoles()
    {
        var ct = TestContext.Current.CancellationToken;
        var userId = Guid.NewGuid();

        ActAs(userId, "Customer,Courier");
        var response = await Client.GetAsync("/api/v1/auth/me", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("userId").GetGuid().Should().Be(userId);
        json.RootElement.GetProperty("roles").EnumerateArray().Select(r => r.GetString())
            .Should().BeEquivalentTo("Customer", "Courier");
    }

    [Fact]
    public async Task Login_ShouldPutTheEmailInTheToken_AsTheUserTypedIt()
    {
        var ct = TestContext.Current.CancellationToken;
        const string email = "Mixed.Case@Me.Test";
        const string password = "Mixed#Pass123";

        using (var scope = Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
            var user = new AppIdentityUser { Id = Guid.NewGuid(), Email = email, UserName = email };
            (await userManager.CreateAsync(user, password)).Succeeded.Should().BeTrue();
        }

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Password = password }, ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await response.Content.ReadFromJsonAsync<LoginUserResponse>(ct))!;

        var emailClaim = new JwtSecurityTokenHandler().ReadJwtToken(login.Token).Claims
            .First(c => c.Type == ClaimTypes.Email || c.Type == JwtRegisteredClaimNames.Email).Value;
        emailClaim.Should().Be(email);
    }
}
