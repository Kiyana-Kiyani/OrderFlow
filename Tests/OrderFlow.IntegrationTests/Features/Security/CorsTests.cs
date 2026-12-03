using FluentAssertions;
using OrderFlow.IntegrationTests.Fixtures;

namespace OrderFlow.IntegrationTests.Features.Security;

public class CorsTests : BaseIntegrationTest
{
    public CorsTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Preflight_FromAnAllowedOrigin_ShouldBeAllowed()
    {
        var response = await SendPreflightAsync("http://localhost:5173");

        response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values).Should().BeTrue();
        values!.Should().ContainSingle().Which.Should().Be("http://localhost:5173");
    }

    [Fact]
    public async Task Preflight_FromAnUnknownOrigin_ShouldNotBeAllowed()
    {
        var response = await SendPreflightAsync("https://evil.example");

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    private async Task<HttpResponseMessage> SendPreflightAsync(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/restaurants");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return await Client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
