using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions;
using OrderFlow.Contracts.Redis;
using StackExchange.Redis;
using System.Security.Claims;

namespace OrderFlow.Infrastructure.Notifications
{
    public class OrderHubFilter : IHubFilter
    {
        private readonly IDatabase _redisDb;
        private readonly ILogger<OrderHubFilter> _logger;
        private readonly IServiceScopeFactory _scopeFactory;
        public OrderHubFilter(IConnectionMultiplexer redisConnection, ILogger<OrderHubFilter> logger, IServiceScopeFactory scopeFactory)
        {
            _redisDb = redisConnection.GetDatabase();
            _logger = logger;
            _scopeFactory = scopeFactory;
        }
        public async Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next)
        {
            if (context.Hub is Contracts.Hubs.OrderHub)
            {
                var userId = context.Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var roles = context.Context.User?.FindAll(ClaimTypes.Role);
                _logger.LogInformation("SignalR Client Connecting. User: {UserId}", userId);

                if (roles == null)
                {
                    _logger.LogWarning("User {UserId} has no roles.", userId);
                    await next(context);
                    return;
                }

                foreach (var roleClaim in roles)
                {
                    var role = roleClaim.Value;
                    _logger.LogInformation("User {UserId} has role: {Role}", userId, roleClaim.Value);

                    if (role == "Courier" && !string.IsNullOrEmpty(userId))
                    {
                        var userIDLower = userId.ToLowerInvariant();
                        await context.Hub.Groups.AddToGroupAsync(context.Context.ConnectionId, "Couriers");
                        await context.Hub.Groups.AddToGroupAsync(context.Context.ConnectionId, $"Courier_{userIDLower}");

                        await _redisDb.StringSetAsync(CourierRedisKeys.Presence(userIDLower), "Online", CourierRedisKeys.PresenceTtl);
                    }
                    else if (role == "Owner" && Guid.TryParse(userId, out var ownerId))
                    {
                        foreach (var restaurantId in await GetOwnerRestaurantIdsAsync(ownerId, context.Context.ConnectionAborted))
                            await context.Hub.Groups.AddToGroupAsync(context.Context.ConnectionId, $"Restaurant_{restaurantId}");
                    }
                    else if (role == "Customer" && !string.IsNullOrEmpty(userId))
                    {
                        await context.Hub.Groups.AddToGroupAsync(context.Context.ConnectionId, $"Customer_{userId}");
                    }
                    else if (role == "Admin")
                    {
                        await context.Hub.Groups.AddToGroupAsync(context.Context.ConnectionId, "Admins");
                    }
                }

            }
            await next(context);
        }

        private async Task<List<Guid>> GetOwnerRestaurantIdsAsync(Guid ownerId, CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();

            return await db.Restaurants
                .Where(r => r.OwnerUserId == ownerId)
                .Select(r => r.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task OnDisconnectedAsync(HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next)
        {
            if (context.Hub is Contracts.Hubs.OrderHub)
            {
                var userId = context.Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                var isCourier = context.Context.User?.IsInRole("Courier") == true;

                if (isCourier && !string.IsNullOrEmpty(userId))
                {
                    var courierId = userId.ToLowerInvariant();
                    await _redisDb.KeyDeleteAsync(CourierRedisKeys.Presence(courierId));
                    await _redisDb.GeoRemoveAsync(CourierRedisKeys.Locations, courierId);
                    _logger.LogInformation("Courier {UserId} disconnected. Presence and location removed from Redis.", userId);
                }
            }

            await next(context, exception);
        }
    }
}
