using FluentAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Contracts.Hubs;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Features.Auth;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;

namespace OrderFlow.IntegrationTests.Features.Security;

public class OrderHubSecurityTests : BaseIntegrationTest
{
    public OrderHubSecurityTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Hub_ShouldReject_AnonymousConnections()
    {
        var anonymous = Factory.CreateClient();

        var response = await anonymous.PostAsync("/hubs/orders/negotiate?negotiateVersion=1", null, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Hub_ShouldNotWrite_TheAccessTokenFromTheUrl_IntoTheLogs()
    {
        const string secretToken = "eyJ-secret-token-that-must-never-be-logged";

        await Client.PostAsync($"/hubs/orders/negotiate?negotiateVersion=1&access_token={secretToken}", null,
            TestContext.Current.CancellationToken);

        var logs = Factory.Services.GetRequiredService<TestLogSink>().RenderedEvents().ToList();
        logs.Should().NotBeEmpty("the request itself is still logged");
        logs.Should().NotContain(line => line.Contains(secretToken), "a logged token can be stolen from Seq and used to log in");
    }

    [Fact]
    public async Task Owner_WithTwoRestaurants_ShouldReceiveLiveMessages_ForBoth()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var first = new Restaurant(ownerId, "First Kitchen", "Berlin Mitte", 52.52, 13.40);
        var second = new Restaurant(ownerId, "Second Kitchen", "Berlin Wedding", 52.55, 13.36);
        await SeedAsync(first, second);

        await using var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(Factory.Server.BaseAddress, "hubs/orders"), options =>
            {
                options.HttpMessageHandlerFactory = _ => Factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.Headers["Authorization"] = "TestAuth";
                options.Headers[TestAuthHandler.UserIdHeader] = ownerId.ToString();
                options.Headers[TestAuthHandler.RoleHeader] = "Owner";
            })
            .Build();

        var received = new TaskCompletionSource<Guid>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<Guid>("Ping", restaurantId => received.TrySetResult(restaurantId));
        await connection.StartAsync(ct);


        var hub = Factory.Services.GetRequiredService<IHubContext<OrderHub>>();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        while (!received.Task.IsCompleted && !timeout.IsCancellationRequested)
        {
            await hub.Clients.Group($"Restaurant_{second.Id}").SendAsync("Ping", second.Id, ct);
            await Task.WhenAny(received.Task, Task.Delay(200, ct));
        }

        received.Task.IsCompleted.Should().BeTrue("the owner must be in the group of their second restaurant");
        (await received.Task).Should().Be(second.Id);
    }
}
