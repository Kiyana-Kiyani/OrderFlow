using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Features.Admin.GetAllUsers;
using OrderFlow.Application.Features.Admin.GetUserById;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Admin;

public class AdminUserTests : BaseIntegrationTest
{
    public AdminUserTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Admin_CanListUsers_WithTheirRoles()
    {
        var userId = await CreateUserAsync("list.me@example.com", "Owner");
        ActAs(Guid.NewGuid(), "Admin");

        var users = await Client.GetFromJsonAsync<List<GetAllUsersResponse>>("/api/v1/admin/users", Ct);

        var user = users!.Should().ContainSingle(u => u.UserId == userId).Subject;
        user.Email.Should().Be("list.me@example.com");
        user.Roles.Should().Contain("Owner");
    }

    [Fact]
    public async Task Admin_CanGetOneUser()
    {
        var userId = await CreateUserAsync("one.user@example.com", "Customer");
        ActAs(Guid.NewGuid(), "Admin");

        var user = await Client.GetFromJsonAsync<GetUserByIdResponse>($"/api/v1/admin/users/{userId}", Ct);

        user!.Email.Should().Be("one.user@example.com");
        user.Roles.Should().Equal("Customer");
    }

    [Fact]
    public async Task GetUser_ForAnUnknownUser_ShouldReturn404()
    {
        ActAs(Guid.NewGuid(), "Admin");

        var response = await Client.GetAsync($"/api/v1/admin/users/{Guid.NewGuid()}", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Admin_CanRemoveARoleFromAUser()
    {
        var userId = await CreateUserAsync("demote.me@example.com", "Owner");
        ActAs(Guid.NewGuid(), "Admin");

        var response = await Client.DeleteAsync($"/api/v1/admin/users/{userId}/roles/Owner", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetRolesAsync(userId)).Should().NotContain("Owner");
    }

    [Fact]
    public async Task Admin_CannotRemoveTheirOwnAdminRole()
    {
        var adminId = await CreateUserAsync("only.admin@example.com", "Admin");
        ActAs(adminId, "Admin");

        var response = await Client.DeleteAsync($"/api/v1/admin/users/{adminId}/roles/Admin", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden, "an admin who removes their own role can lock everyone out");
        (await GetRolesAsync(adminId)).Should().Contain("Admin");
    }

    [Fact]
    public async Task NonAdmin_CannotListUsers()
    {
        ActAs(Guid.NewGuid(), "Owner");

        var response = await Client.GetAsync("/api/v1/admin/users", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> CreateUserAsync(string email, string role)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var user = new AppIdentityUser { Id = Guid.NewGuid(), Email = email, UserName = email };
        (await userManager.CreateAsync(user, "Strong#Pass123")).Succeeded.Should().BeTrue();
        (await userManager.AddToRoleAsync(user, role)).Succeeded.Should().BeTrue();
        return user.Id;
    }

    private async Task<IList<string>> GetRolesAsync(Guid userId)
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var user = await userManager.FindByIdAsync(userId.ToString());
        return await userManager.GetRolesAsync(user!);
    }
}
