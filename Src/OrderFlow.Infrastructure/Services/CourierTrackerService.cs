using OrderFlow.Application.Abstractions;
using OrderFlow.Contracts.Redis;
using StackExchange.Redis;

namespace OrderFlow.Infrastructure.Services
{
    public class CourierTrackerService : ICourierTrackerService
    {
        private readonly IDatabase _redisDb;

        public CourierTrackerService(IConnectionMultiplexer redisConnection)
        {
            _redisDb = redisConnection.GetDatabase();
        }

        public async Task TrackLocationAsync(Guid courierId, double latitude, double longitude)
        {
            string courierIdStr = courierId.ToString();
            await _redisDb.GeoAddAsync(CourierRedisKeys.Locations, longitude, latitude, courierIdStr);

            await _redisDb.KeyExpireAsync(CourierRedisKeys.Presence(courierIdStr), CourierRedisKeys.PresenceTtl);
        }
        public async Task RemoveFromLiveTrackingAsync(Guid courierId)
        {
            string courierIdStr = courierId.ToString();

            await _redisDb.GeoRemoveAsync(CourierRedisKeys.Locations, courierIdStr);
            await _redisDb.KeyDeleteAsync(CourierRedisKeys.Presence(courierIdStr));
        }
    }
}
