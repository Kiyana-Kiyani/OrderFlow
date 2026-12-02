using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Features.Auth.Login;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Identity;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Fixtures;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Auth;

public class RefreshClaimsTests : BaseIntegrationTest
{
    public RefreshClaimsTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Refresh_ForOwner_ShouldKeepTheRestaurantIdClaim()
    {
        var ct = TestContext.Current.CancellationToken;
        const string email = "owner@refresh.test";
        const string password = "Owner#Pass123";

        // Arrange: a real owner with a restaurant
        var restaurantId = await SeedOwnerWithRestaurantAsync(email, password, ct);

        var loginResponse = await Client.PostAsJsonAsync("/api/v1/auth/login", new { Email = email, Password = password }, ct);
        loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = (await loginResponse.Content.ReadFromJsonAsync<LoginUserResponse>(ct))!;
        ReadClaim(login.Token, "RestaurantId").Should().Be(restaurantId.ToString(), "login adds the claim");

        // Act
        var refreshResponse = await Client.PostAsJsonAsync("/api/v1/auth/refresh",
            new { ExpiredToken = login.Token, RefreshToken = login.RefreshToken }, ct);

        // Assert: the new token must have the same claims, or the owner loses access to their restaurant
        refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var refresh = (await refreshResponse.Content.ReadFromJsonAsync<LoginUserResponse>(ct))!;
        ReadClaim(refresh.Token, "RestaurantId").Should().Be(restaurantId.ToString());
    }

    private async Task<Guid> SeedOwnerWithRestaurantAsync(string email, string password, CancellationToken ct)
    {
        using var scope = Factory.Services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppIdentityUser>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (!await roleManager.RoleExistsAsync("Owner"))
            await roleManager.CreateAsync(new IdentityRole<Guid>("Owner"));

        var user = new AppIdentityUser { Id = Guid.NewGuid(), Email = email, UserName = email };
        (await userManager.CreateAsync(user, password)).Succeeded.Should().BeTrue();
        await userManager.AddToRoleAsync(user, "Owner");

        var restaurant = new Restaurant(user.Id, "Refresh Diner", "Berlin Wedding", 52.55, 13.36);
        dbContext.Restaurants.Add(restaurant);
        await dbContext.SaveChangesAsync(ct);

        return restaurant.Id;
    }

    private static string? ReadClaim(string token, string type) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.FirstOrDefault(c => c.Type == type)?.Value;
}
