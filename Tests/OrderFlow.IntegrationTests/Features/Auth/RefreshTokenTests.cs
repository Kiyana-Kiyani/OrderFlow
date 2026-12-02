using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using OrderFlow.IntegrationTests.Fixtures;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Features.Auth;

public class RefreshTokenTests : BaseIntegrationTest
{
    // A key the server doesn't know, used to build a forged token.
    private const string AttackerKey = "AttackerOwnSecretKeyThatTheServerDoesNotKnow99!";

    // Read from the app's own configuration (appsettings.Testing.json), so the test can't get out of sync with it.
    private readonly string _issuer;
    private readonly string _audience;
    private readonly string _realKey;

    public RefreshTokenTests(IntegrationTestWebFactory factory) : base(factory)
    {
        var jwt = Factory.Services.GetRequiredService<IConfiguration>().GetSection("Jwt");
        _issuer = jwt["Issuer"]!;
        _audience = jwt["Audience"]!;
        _realKey = jwt["SecretKey"]!;
    }

    [Fact]
    public async Task Refresh_WithMalformedToken_ShouldReturn401()
    {
        var response = await RefreshAsync("this-is-not-a-jwt", "any-refresh-token");

        await ShouldBeUnauthorizedProblemAsync(response);
    }

    [Fact]
    public async Task Refresh_WithTokenSignedByAnotherKey_ShouldReturn401()
    {
        // A forged token: right issuer and audience, but signed with a key the server doesn't know.
        var forgedToken = CreateToken(AttackerKey, Guid.NewGuid());

        var response = await RefreshAsync(forgedToken, "any-refresh-token");

        await ShouldBeUnauthorizedProblemAsync(response);
    }

    [Fact]
    public async Task Refresh_WithValidTokenButUnknownRefreshToken_ShouldReturn401()
    {
        // The access token is genuine, but the user and refresh token don't exist.
        var genuineToken = CreateToken(_realKey, Guid.NewGuid());

        var response = await RefreshAsync(genuineToken, "unknown-refresh-token");

        await ShouldBeUnauthorizedProblemAsync(response);
    }

    private Task<HttpResponseMessage> RefreshAsync(string expiredToken, string refreshToken) =>
        Client.PostAsJsonAsync("/api/v1/auth/refresh",
            new { ExpiredToken = expiredToken, RefreshToken = refreshToken },
            TestContext.Current.CancellationToken);

    private static async Task ShouldBeUnauthorizedProblemAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "any invalid refresh attempt means 'log in again', not a client or server error");

        // The frontend should get the same ProblemDetails shape as every other error.
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("status").GetInt32().Should().Be(401);
    }

    private string CreateToken(string signingKey, Guid userId)
    {
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)), SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) },
            expires: DateTime.UtcNow.AddMinutes(-5), // already expired, like a real refresh request
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
