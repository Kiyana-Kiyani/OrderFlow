namespace OrderFlow.Application.Common.Demo
{
    public static class DemoAccounts
    {
        public const string OwnerEmail = "owner.demo@example.com";
        public const string CourierEmail = "courier.demo@example.com";
        public const string CustomerEmail = "customer.demo@example.com";

        public static readonly IReadOnlyDictionary<string, string> EmailByRole =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Customer"] = CustomerEmail,
                ["Owner"] = OwnerEmail,
                ["Courier"] = CourierEmail
            };

        public static readonly IReadOnlyList<DemoAddress> SampleAddresses =
        [
            new("Alexanderplatz 1, 10178 Berlin", 52.5219, 13.4132),
            new("Pariser Platz 1, 10117 Berlin", 52.5163, 13.3777),
            new("Potsdamer Platz 1, 10785 Berlin", 52.5096, 13.3759)
        ];

        public static readonly DemoLocation CourierLocation = new(52.5150, 13.4150);

        public const decimal MinPrice = 1m;
        public const decimal MaxPrice = 50m;

        public static bool IsDemo(string? email) =>
            email is not null && EmailByRole.Values.Contains(email, StringComparer.OrdinalIgnoreCase);

        public static DemoAddress? FindAddress(string? address) =>
            SampleAddresses.FirstOrDefault(a => string.Equals(a.Address, address?.Trim(), StringComparison.Ordinal));
    }

    public record DemoAddress(string Address, double Latitude, double Longitude);

    public record DemoLocation(double Latitude, double Longitude);
}
