namespace OrderFlow.Contracts.Redis
{
    public static class CourierRedisKeys
    {
        public const string Locations = "couriers:locations";
        public static readonly TimeSpan PresenceTtl = TimeSpan.FromMinutes(10);
        public const double NearSearchRadiusKm = 3;
        public const double WideSearchRadiusKm = 6;
        public static string Presence(string courierId) => $"presence:courier:{courierId}";
    }
}
