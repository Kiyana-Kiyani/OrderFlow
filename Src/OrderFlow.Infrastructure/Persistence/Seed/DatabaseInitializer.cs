using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderFlow.Domain.Constants;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Identity;

namespace OrderFlow.Infrastructure.Persistence.Seed
{
    public static class DatabaseInitializer
    {
        public const string DemoOwnerEmail = "owner.demo@example.com";
        public const string DemoCourierEmail = "courier.demo@example.com";
        public const string DemoCustomerEmail = "customer.demo@example.com";

        public static async Task InitializeAsync(IServiceProvider services, bool migrateDatabase, SeedOptions seed,
            CancellationToken cancellationToken = default)
        {
            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;
            var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

            if (migrateDatabase)
            {
                await provider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync(cancellationToken);
                logger.LogInformation("Database migrations applied.");
            }

            await SeedRolesAsync(provider);

            await SeedAdminAsync(provider, seed.Admin, logger);

            if (seed.DemoData.Enabled)
                await SeedDemoDataAsync(provider, seed.DemoData, logger, cancellationToken);
        }

        private static async Task SeedRolesAsync(IServiceProvider provider)
        {
            var roleManager = provider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            foreach (var roleName in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                    EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole<Guid>(roleName)), $"create role {roleName}");
            }
        }

        private static async Task SeedAdminAsync(IServiceProvider provider, AdminSeedOptions admin, ILogger logger)
        {
            if (string.IsNullOrWhiteSpace(admin.Email) || string.IsNullOrWhiteSpace(admin.Password))
            {
                logger.LogWarning("No admin account configured (Seed:Admin:Email / Seed:Admin:Password). Skipping admin seed.");
                return;
            }

            await EnsureUserAsync(provider, admin.Email, admin.Password, Roles.Admin);
            logger.LogInformation("Admin account {Email} is ready.", admin.Email);
        }

        private static async Task SeedDemoDataAsync(IServiceProvider provider, DemoDataSeedOptions demo, ILogger logger,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(demo.Password))
            {
                logger.LogWarning("Demo data is enabled but Seed:DemoData:Password is empty. Skipping demo data.");
                return;
            }

            var owner = await EnsureUserAsync(provider, DemoOwnerEmail, demo.Password, Roles.Owner);
            var courier = await EnsureUserAsync(provider, DemoCourierEmail, demo.Password, Roles.Courier);
            await EnsureUserAsync(provider, DemoCustomerEmail, demo.Password, Roles.Customer);

            var dbContext = provider.GetRequiredService<ApplicationDbContext>();

            if (!await dbContext.Couriers.AnyAsync(c => c.Id == courier.Id, cancellationToken))
                dbContext.Couriers.Add(new Courier(courier.Id, "Demo Courier", VehicleType.Bicycle));

            if (!await dbContext.Restaurants.AnyAsync(r => r.OwnerUserId == owner.Id, cancellationToken))
            {
                var pizza = new Restaurant(owner.Id, "Demo Pizza", "Oranienstraße 10, Berlin", 52.5010, 13.4190,
                    "Stone-oven pizza.");
                pizza.AddMenuItem("Margherita", 9.50m, "Tomato, mozzarella, basil");
                pizza.AddMenuItem("Salami", 11.00m, "Tomato, mozzarella, salami");
                pizza.AddMenuItem("Tiramisu", 5.50m);

                var bowls = new Restaurant(owner.Id, "Demo Bowls", "Kastanienallee 20, Berlin", 52.5380, 13.4100,
                    "Fresh bowls and salads.");
                bowls.AddMenuItem("Falafel Bowl", 10.50m, "Falafel, hummus, rice, salad");
                bowls.AddMenuItem("Chicken Bowl", 12.00m, "Grilled chicken, rice, vegetables");
                bowls.AddMenuItem("Lemonade", 3.50m);

                dbContext.Restaurants.AddRange(pizza, bowls);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Demo data is ready. Demo users: {Owner}, {Courier}, {Customer}.",
                DemoOwnerEmail, DemoCourierEmail, DemoCustomerEmail);
        }

        private static async Task<AppIdentityUser> EnsureUserAsync(IServiceProvider provider, string email, string password, string role)
        {
            var userManager = provider.GetRequiredService<UserManager<AppIdentityUser>>();

            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new AppIdentityUser { Id = Guid.NewGuid(), Email = email, UserName = email, EmailConfirmed = true };
                EnsureSucceeded(await userManager.CreateAsync(user, password), $"create user {email}");
            }

            if (!await userManager.IsInRoleAsync(user, role))
                EnsureSucceeded(await userManager.AddToRoleAsync(user, role), $"add {email} to role {role}");

            return user;
        }

        private static void EnsureSucceeded(IdentityResult result, string action)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Seeding failed: could not {action}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
        }
    }
}
