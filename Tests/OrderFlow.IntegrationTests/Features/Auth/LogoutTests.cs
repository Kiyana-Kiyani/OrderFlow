using FluentAssertions;
using OrderFlow.Application.Features.Auth.Login;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Auth;

public class LogoutTests : BaseIntegrationTest
{
    public LogoutTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AfterLogout_TheRefreshToken_ShouldNoLongerWork()
    {
        var ct = TestContext.Current.CancellationToken;
        (await Client.PostAsJsonAsync("/api/v1/auth/register",
            new { Email = "logout@example.com", Password = "Logout#Pass123" }, ct)).EnsureSuccessStatusCode();

        var login = await Client.PostAsJsonAsync("/api/v1/auth/login",
            new { Email = "logout@example.com", Password = "Logout#Pass123" }, ct);
        var tokens = (await login.Content.ReadFromJsonAsync<LoginUserResponse>(ct))!;

        ActAs(tokens.UserId, "Customer");
        (await Client.PostAsync("/api/v1/auth/logout", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var refresh = await Client.PostAsJsonAsync("/api/v1/auth/refresh",
            new { ExpiredToken = tokens.Token, RefreshToken = tokens.RefreshToken }, ct);

        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized, "logout must end the session on the server, too");
    }
}
