using FluentAssertions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OrderFlow.Application.Abstractions;
using OrderFlow.Contracts.Hubs;
using OrderFlow.Infrastructure.Notifications;
using OrderFlow.IntegrationTests.Fixtures;
using StackExchange.Redis;
using System.Security.Claims;

namespace OrderFlow.IntegrationTests.Features.Couriers;

// "Online" means: the courier has a live SignalR connection, so the worker can reach them in real time.
public class CourierPresenceTests : BaseIntegrationTest
{
    private readonly IDatabase _redis;

    public CourierPresenceTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _redis = Factory.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
    }

    [Fact]
    public async Task LocationUpdate_ShouldNotShortenThePresence_OfAConnectedCourier()
    {
        var courierId = Guid.NewGuid();

        // Arrange: the courier connected to the hub, which marks them Online for 30 minutes
        await _redis.StringSetAsync(PresenceKey(courierId), "Online", TimeSpan.FromMinutes(30));

        // Act
        await TrackLocationAsync(courierId);

        // Assert: a location update must not make them "Offline" a few minutes later while still connected
        var ttl = await _redis.KeyTimeToLiveAsync(PresenceKey(courierId));
        ttl.Should().BeGreaterThan(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task LocationUpdate_ShouldNotMarkACourierOnline_WithoutAHubConnection()
    {
        var courierId = Guid.NewGuid();

        await TrackLocationAsync(courierId);

        // Without a connection, SignalR messages would be lost. The worker must send a push instead.
        (await _redis.KeyExistsAsync(PresenceKey(courierId))).Should().BeFalse();
        (await _redis.GeoPositionAsync("couriers:locations", courierId.ToString())).Should().NotBeNull(
            "the location is still stored, so the courier can get push notifications");
    }

    [Fact]
    public async Task Disconnect_ShouldRemovePresence_WhenCourierIsNotTheUsersFirstRole()
    {
        var courierId = Guid.NewGuid();
        await _redis.StringSetAsync(PresenceKey(courierId), "Online", TimeSpan.FromMinutes(30));

        // A user can have several roles. Here "Courier" is the second one.
        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, courierId.ToString()),
            new Claim(ClaimTypes.Role, "Customer"),
            new Claim(ClaimTypes.Role, "Courier")
        }, "Test"));

        var filter = new OrderHubFilter(
            Factory.Services.GetRequiredService<IConnectionMultiplexer>(),
            NullLogger<OrderHubFilter>.Instance);

        var context = new HubLifetimeContext(new FakeCallerContext(user), Factory.Services, new OrderHub());

        // Act
        await filter.OnDisconnectedAsync(context, null, (_, _) => Task.CompletedTask);

        // Assert
        (await _redis.KeyExistsAsync(PresenceKey(courierId))).Should().BeFalse();
    }

    private async Task TrackLocationAsync(Guid courierId)
    {
        using var scope = Factory.Services.CreateScope();
        var tracker = scope.ServiceProvider.GetRequiredService<ICourierTrackerService>();
        await tracker.TrackLocationAsync(courierId, 52.52, 13.40);
    }

    private static string PresenceKey(Guid courierId) => $"presence:courier:{courierId}";

    // The smallest possible SignalR connection: only the user matters for the hub filter.
    private sealed class FakeCallerContext(ClaimsPrincipal user) : HubCallerContext
    {
        public override string ConnectionId => "test-connection";
        public override string? UserIdentifier => user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        public override ClaimsPrincipal? User => user;
        public override IDictionary<object, object?> Items { get; } = new Dictionary<object, object?>();
        public override IFeatureCollection Features { get; } = new FeatureCollection();
        public override CancellationToken ConnectionAborted => CancellationToken.None;
        public override void Abort() { }
    }
}
