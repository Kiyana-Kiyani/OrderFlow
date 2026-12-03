namespace OrderFlow.Infrastructure.Persistence.Seed
{
    public class SeedOptions
    {
        public const string SectionName = "Seed";

        public AdminSeedOptions Admin { get; set; } = new();
        public DemoDataSeedOptions DemoData { get; set; } = new();
    }
    public class AdminSeedOptions
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
    }

    public class DemoDataSeedOptions
    {
        public bool Enabled { get; set; }
        public string? Password { get; set; }
    }
}
