using FluentAssertions;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Features.Restaurants;

public class RestaurantReadEndpointsTests : BaseIntegrationTest
{
    public RestaurantReadEndpointsTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task MyRestaurants_ShouldReturnOnlyTheOwnersRestaurants()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        await SeedAsync(
            new Restaurant(ownerId, "Mine One", "Berlin A", 52.5, 13.4),
            new Restaurant(ownerId, "Mine Two", "Berlin B", 52.5, 13.4),
            new Restaurant(Guid.NewGuid(), "Not Mine", "Berlin C", 52.5, 13.4));

        ActAs(ownerId, "Owner");
        var response = await Client.GetAsync("/api/v1/restaurants/mine", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        json.RootElement.EnumerateArray().Select(r => r.GetProperty("name").GetString())
            .Should().BeEquivalentTo("Mine One", "Mine Two");
    }

    [Fact]
    public async Task RestaurantOrders_ShouldListOnlyPaidOrders_AndFilterByStatus()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var restaurant = new Restaurant(ownerId, "Kitchen View", "Berlin D", 52.5, 13.4);

        var unpaid = NewOrder(restaurant.Id);
        var paid = NewOrder(restaurant.Id);
        paid.MarkPaymentAsSucceeded();
        var preparing = NewOrder(restaurant.Id);
        preparing.MarkPaymentAsSucceeded();
        preparing.StartPreparing();
        var otherRestaurantsOrder = NewOrder(Guid.NewGuid());
        otherRestaurantsOrder.MarkPaymentAsSucceeded();

        await SeedAsync(restaurant, unpaid, paid, preparing, otherRestaurantsOrder);
        ActAs(ownerId, "Owner");

        // All paid orders of this restaurant
        var all = await GetOrderIdsAsync($"/api/v1/restaurants/{restaurant.Id}/orders", ct);
        all.Should().BeEquivalentTo(new[] { paid.Id, preparing.Id }, "unpaid orders are not for the kitchen yet");

        // Only the ones being prepared
        var onlyPreparing = await GetOrderIdsAsync($"/api/v1/restaurants/{restaurant.Id}/orders?status=Preparing", ct);
        onlyPreparing.Should().Equal(preparing.Id);
    }

    [Fact]
    public async Task RestaurantOrders_ShouldListRejectedOrders_UnderCancelled()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var restaurant = new Restaurant(ownerId, "Rejecting Kitchen", "Berlin F", 52.5, 13.4);

        var rejected = NewOrder(restaurant.Id);
        rejected.MarkPaymentAsSucceeded();
        rejected.Reject();
        var unpaidCancelled = NewOrder(restaurant.Id);
        unpaidCancelled.Cancel();

        await SeedAsync(restaurant, rejected, unpaidCancelled);
        ActAs(ownerId, "Owner");

        var cancelled = await GetOrderIdsAsync($"/api/v1/restaurants/{restaurant.Id}/orders?status=Cancelled", ct);
        cancelled.Should().Equal(new[] { rejected.Id }, "a rejected order was paid, so the kitchen saw it and must keep seeing it");
    }

    [Fact]
    public async Task RestaurantOrders_ShouldReturn403_ForAnotherOwner()
    {
        var ct = TestContext.Current.CancellationToken;
        var restaurant = new Restaurant(Guid.NewGuid(), "Someone Else's", "Berlin E", 52.5, 13.4);
        await SeedAsync(restaurant);

        ActAs(Guid.NewGuid(), "Owner");
        var response = await Client.GetAsync($"/api/v1/restaurants/{restaurant.Id}/orders", ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private async Task<List<Guid>> GetOrderIdsAsync(string url, CancellationToken ct)
    {
        var response = await Client.GetAsync(url, ct);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        return json.RootElement.GetProperty("items").EnumerateArray()
            .Select(o => o.GetProperty("orderId").GetGuid())
            .ToList();
    }

    private static CustomerOrder NewOrder(Guid restaurantId)
    {
        var order = new CustomerOrder(Guid.NewGuid(), restaurantId, "Kitchen View", "Berlin Mitte 2", 52.52, 13.40);
        order.AddOrderItem(1, 9m, Guid.NewGuid(), "Ramen");
        return order;
    }
}
