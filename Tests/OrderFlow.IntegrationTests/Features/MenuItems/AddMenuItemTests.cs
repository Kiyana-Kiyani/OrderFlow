using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Application.Features.MenuItems.AddMenuItem;
using OrderFlow.Domain.Entities;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Features.Auth;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.MenuItems;

public class AddMenuItemTests : BaseIntegrationTest
{
    public AddMenuItemTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AddMenuItem_ShouldReturnTheRealIdOfTheSavedItem()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange: a restaurant owned by the user who calls the API
        var ownerId = Guid.NewGuid();
        var restaurant = new Restaurant(ownerId, "Pasta House", "Berlin Mitte", 52.52, 13.405);

        using (var setupScope = Factory.Services.CreateScope())
        {
            var dbContext = setupScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Restaurants.Add(restaurant);
            await dbContext.SaveChangesAsync(ct);
        }

        Client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        Client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
        Client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, ownerId.ToString());
        Client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Owner");

        // Act
        var response = await Client.PostAsJsonAsync(
            $"/api/v1/restaurants/{restaurant.Id}/menu-items",
            new { Name = "Carbonara", Price = 12.5m, Description = "Classic Roman pasta" },
            ct);

        // Assert: the API must return the id the item really has in the database,
        // so the frontend can open, edit or delete it right away.
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<AddMenuItemResponse>(ct);
        body!.MenuItemId.Should().NotBe(Guid.Empty, "a new menu item must get a real id");

        using (var assertScope = Factory.Services.CreateScope())
        {
            var dbContext = assertScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var saved = await dbContext.MenuItems.SingleOrDefaultAsync(m => m.Id == body.MenuItemId, ct);

            saved.Should().NotBeNull("the returned id must point to the saved item");
            saved!.Name.Should().Be("Carbonara");
        }
    }
}
