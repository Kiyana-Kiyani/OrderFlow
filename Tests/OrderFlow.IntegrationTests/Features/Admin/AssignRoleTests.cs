using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Features.Auth;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Admin;

public class AssignRoleTests : BaseIntegrationTest
{
    public AssignRoleTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AssignCourierRole_ShouldSaveTheRole_AndCreateACourierProfile()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange: the Courier role and a normal user
        Guid userId;
        using (var scope = Factory.Services.CreateScope())
        {
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();

            if (!await roleManager.RoleExistsAsync("Courier"))
                await roleManager.CreateAsync(new IdentityRole<Guid>("Courier"));

            var user = new AppIdentityUser { Id = Guid.NewGuid(), Email = "new@courier.test", UserName = "new@courier.test" };
            (await userManager.CreateAsync(user, "Courier#Pass123")).Succeeded.Should().BeTrue();
            userId = user.Id;
        }

        Client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
        Client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Admin");

        // Act
        var response = await Client.PostAsJsonAsync($"/api/v1/admin/users/{userId}/roles", "Courier", ct);

        // Assert: both changes must really be saved, not rolled back
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using (var scope = Factory.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var user = await userManager.FindByIdAsync(userId.ToString());
            (await userManager.IsInRoleAsync(user!, "Courier")).Should().BeTrue("the role must be committed");
            (await dbContext.Couriers.AnyAsync(c => c.Id == userId, ct)).Should().BeTrue("the courier profile must be committed");
        }
    }
}
