using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Common.Demo;
using OrderFlow.Domain.Constants;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Identity;

namespace OrderFlow.Infrastructure.Persistence.Seed
{
    public static class DatabaseInitializer
    {
        public const string DemoOwnerEmail = DemoAccounts.OwnerEmail;
        public const string DemoCourierEmail = DemoAccounts.CourierEmail;
        public const string DemoCustomerEmail = DemoAccounts.CustomerEmail;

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
            logger.LogInformation("Admin account is ready.");
        }

        private static async Task SeedDemoDataAsync(IServiceProvider provider, DemoDataSeedOptions demo, ILogger logger,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(demo.Password))
            {
                logger.LogWarning("Demo data is enabled but Seed:DemoData:Password is empty. Skipping demo data.");
                return;
            }

            var owner = await EnsureUserAsync(provider, DemoOwnerEmail, demo.Password, Roles.Owner, lockoutEnabled: false);
            var courier = await EnsureUserAsync(provider, DemoCourierEmail, demo.Password, Roles.Courier, lockoutEnabled: false);
            await EnsureUserAsync(provider, DemoCustomerEmail, demo.Password, Roles.Customer, lockoutEnabled: false);

            var dbContext = provider.GetRequiredService<ApplicationDbContext>();

            if (!await dbContext.Couriers.AnyAsync(c => c.Id == courier.Id, cancellationToken))
                dbContext.Couriers.Add(new Courier(courier.Id, "Demo Courier", VehicleType.Bicycle));

            await SeedDemoRestaurantsAsync(dbContext, owner.Id, cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);

            await ResetDemoRestaurantsAsync(dbContext, owner.Id, cancellationToken);
            logger.LogInformation("Demo data is ready.");
        }

        public static readonly TimeSpan DemoOrderLifetime = TimeSpan.FromHours(2);

        public static async Task<int> ResetDemoDataAsync(IServiceProvider services, CancellationToken cancellationToken = default)
        {
            using var scope = services.CreateScope();
            var provider = scope.ServiceProvider;
            var userManager = provider.GetRequiredService<UserManager<AppIdentityUser>>();
            var dbContext = provider.GetRequiredService<ApplicationDbContext>();

            var owner = await userManager.FindByEmailAsync(DemoOwnerEmail);
            if (owner is not null)
                await ResetDemoRestaurantsAsync(dbContext, owner.Id, cancellationToken);

            var customer = await userManager.FindByEmailAsync(DemoCustomerEmail);
            if (customer is null)
                return 0;

            var cutoff = DateTime.UtcNow - DemoOrderLifetime;
            return await dbContext.CustomerOrders
                .Where(o => o.CustomerUserId == customer.Id && o.CreatedAt < cutoff)
                .ExecuteDeleteAsync(cancellationToken);
        }

        private static async Task ResetDemoRestaurantsAsync(ApplicationDbContext dbContext, Guid ownerId,
            CancellationToken cancellationToken)
        {
            var restaurants = await dbContext.Restaurants
                .Include(r => r.MenuItems)
                .Where(r => r.OwnerUserId == ownerId)
                .ToListAsync(cancellationToken);

            foreach (var restaurant in restaurants)
            {
                var demo = DemoRestaurants.All.FirstOrDefault(d => d.Name == restaurant.Name);
                if (demo is null)
                    continue;

                restaurant.Activate();
                foreach (var item in restaurant.MenuItems)
                {
                    var seeded = demo.Menu.FirstOrDefault(m => m.Name == item.Name);
                    if (seeded is null)
                        continue;

                    if (item.Price != seeded.Price)
                        restaurant.ChangeMenuItemPrice(item.Id, seeded.Price);
                    if (!item.IsAvailable)
                        restaurant.MarkMenuItemAvailable(item.Id);
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        private static async Task SeedDemoRestaurantsAsync(ApplicationDbContext dbContext, Guid ownerId,
            CancellationToken cancellationToken)
        {
            var existingNames = await dbContext.Restaurants
                .Where(r => r.OwnerUserId == ownerId)
                .Select(r => r.Name)
                .ToListAsync(cancellationToken);

            foreach (var demo in DemoRestaurants.All)
            {
                if (existingNames.Contains(demo.Name))
                    continue;

                var restaurant = new Restaurant(ownerId, demo.Name, demo.Address, demo.Latitude, demo.Longitude,
                    demo.Description);
                foreach (var item in demo.Menu)
                    restaurant.AddMenuItem(item.Name, item.Price, item.Description);

                dbContext.Restaurants.Add(restaurant);
            }
        }

        private static async Task<AppIdentityUser> EnsureUserAsync(IServiceProvider provider, string email, string password, string role,
            bool lockoutEnabled = true)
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

            if (user.LockoutEnabled != lockoutEnabled)
                EnsureSucceeded(await userManager.SetLockoutEnabledAsync(user, lockoutEnabled), $"set lockout for {email}");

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
