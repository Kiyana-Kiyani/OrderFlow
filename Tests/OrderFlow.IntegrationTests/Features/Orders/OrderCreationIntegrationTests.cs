using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Features.Auth;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Orders;

public class OrderCreationIntegrationTests : BaseIntegrationTest
{
    public OrderCreationIntegrationTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateOrder_ShouldSaveOrderInDatabase_WithCreatedAndPendingStatus()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange 
        var currentCustomerId = Guid.NewGuid();
        var burgerItemId = Guid.NewGuid();
        var pieItemId = Guid.NewGuid();
        var ownerUserId = Guid.NewGuid();

        var testRestaurant = new Restaurant
        (
            ownerUserId: ownerUserId,
            name: "McDonalds",
            address: "Berlin Central Station",
            latitude: 52.5251,
            longitude: 13.3694,
            description: "Famous fast food restaurant"
        );

        testRestaurant.AddMenuItem("Big Mac Menu", 45m, "Includes a Big Mac, fries, and a drink");
        testRestaurant.AddMenuItem("Apple Pie", 10m, "Delicious apple pie with cinnamon");

        using (var setupScope = Factory.Services.CreateScope())
        {
            var dbContext = setupScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Restaurants.Add(testRestaurant);
            await dbContext.SaveChangesAsync(ct);
        }

        var createOrderCommand = new
        {
            RestaurantId = testRestaurant.Id,
            CustomerAddress = "Berlin Alexanderplatz",
            CustomerLatitude = 52.5200,
            CustomerLongitude = 13.4050,
            Items = new[]
            {
                new { MenuItemId = testRestaurant.MenuItems.First().Id, Quantity = 2 },
                new { MenuItemId = testRestaurant.MenuItems.Last().Id, Quantity = 1 }
            }
        };

        Client.DefaultRequestHeaders.Remove("X-Test-UserId");
        Client.DefaultRequestHeaders.Add("X-Test-UserId", currentCustomerId.ToString());
        Client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Customer");

        // Act 
        var response = await Client.PostAsJsonAsync("/api/v1/orders", createOrderCommand, ct);

        // Assert 
        IEnumerable<HttpStatusCode> codes = new[] { HttpStatusCode.Created, HttpStatusCode.OK };

        response.StatusCode.Should().BeOneOf(codes, "The API should accept valid order structures from authenticated customers.");

        using (var assertScope = Factory.Services.CreateScope())
        {
            var dbContext = assertScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var savedOrder = await dbContext.CustomerOrders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.CustomerUserId == currentCustomerId, ct);

            savedOrder.Should().NotBeNull("The order must be successfully persisted in the SQL database.");

            savedOrder!.RestaurantId.Should().Be(testRestaurant.Id);

            savedOrder.Status.Should().Be(OrderStatus.Created,
                "A brand new order lifecycle must always begin with 'Created' status.");

            savedOrder.Payment.Should().Be(PaymentStatus.Pending,
                "Initial order creation requires payment verification, so status must be 'Pending'.");
            savedOrder.OrderItems.Should().HaveCount(2, "The order items collection must match the request payload.");
            savedOrder.TotalAmount.Should().Be(100m, "The domain logic should auto-calculate the total sum (2 * 45 + 1 * 10 = 100).");
        }
    }

    [Fact]
    public async Task CreateOrder_WithNoItems_ShouldBeRejectedByValidator_AndNotSaveAnything()
    {
        var ct = TestContext.Current.CancellationToken;

        // Arrange: a real, active restaurant, so only the validator's "Items must not be empty" rule can reject this.
        // The handler and the domain accept an empty item list, so if the validator is skipped the order is saved.
        var currentCustomerId = Guid.NewGuid();
        var testRestaurant = new Restaurant(
            ownerUserId: Guid.NewGuid(),
            name: "Empty Order Bistro",
            address: "Berlin Mitte",
            latitude: 52.5200,
            longitude: 13.4050,
            description: "Used to test request validation");

        using (var setupScope = Factory.Services.CreateScope())
        {
            var dbContext = setupScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Restaurants.Add(testRestaurant);
            await dbContext.SaveChangesAsync(ct);
        }

        var createOrderCommand = new
        {
            RestaurantId = testRestaurant.Id,
            CustomerAddress = "Berlin Alexanderplatz",
            CustomerLatitude = 52.5200,
            CustomerLongitude = 13.4050,
            Items = Array.Empty<object>()
        };

        Client.DefaultRequestHeaders.Remove("X-Test-UserId");
        Client.DefaultRequestHeaders.Add("X-Test-UserId", currentCustomerId.ToString());
        Client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Customer");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/orders", createOrderCommand, ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            "PlaceOrderCommandValidator requires at least one item, so the request must never reach the handler.");

        using (var assertScope = Factory.Services.CreateScope())
        {
            var dbContext = assertScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var orderExists = await dbContext.CustomerOrders
                .AnyAsync(o => o.CustomerUserId == currentCustomerId, ct);

            orderExists.Should().BeFalse("an invalid request must not create an order.");
        }
    }

    [Theory]
    [InlineData("Courier")]
    [InlineData("Owner")]
    public async Task OrderEndpoints_ShouldReturn403_ForUsersWhoAreNotCustomers(string role)
    {
        var ct = TestContext.Current.CancellationToken;

        Client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
        Client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, role);

        var placeResponse = await Client.PostAsJsonAsync("/api/v1/orders", new { RestaurantId = Guid.NewGuid() }, ct);
        var cancelResponse = await Client.PostAsync($"/api/v1/orders/{Guid.NewGuid()}/cancel", null, ct);

        // The role check runs before validation and before the database, so the request data doesn't matter.
        placeResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        cancelResponse.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}