using FluentAssertions;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Features.Couriers;

public class CourierReadEndpointsTests : BaseIntegrationTest
{
    public CourierReadEndpointsTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Me_ShouldReturnTheCouriersProfile()
    {
        var ct = TestContext.Current.CancellationToken;
        var courierId = Guid.NewGuid();
        await SeedAsync(new Courier(courierId, "Rita Rider", VehicleType.Scooter));

        ActAs(courierId, "Courier");
        var response = await Client.GetAsync("/api/v1/couriers/me", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        json.RootElement.GetProperty("name").GetString().Should().Be("Rita Rider");
        json.RootElement.GetProperty("vehicleType").GetString().Should().Be("Scooter");
        json.RootElement.GetProperty("isAvailable").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task MyDeliveries_ShouldListOnlyMyActiveDeliveries_WithBothAddresses()
    {
        var ct = TestContext.Current.CancellationToken;
        var courierId = Guid.NewGuid();
        var restaurant = new Restaurant(Guid.NewGuid(), "Pickup Point", "Berlin Pickup Street 1", 52.50, 13.41);

        var mine = ReadyOrder(restaurant.Id);
        mine.AssignCourier(courierId);

        var delivered = ReadyOrder(restaurant.Id);
        delivered.AssignCourier(courierId);
        delivered.TransitionToOutForDelivery(courierId);
        delivered.TransitionToDelivered(courierId);

        var someoneElses = ReadyOrder(restaurant.Id);
        someoneElses.AssignCourier(Guid.NewGuid());

        await SeedAsync(restaurant, mine, delivered, someoneElses);

        ActAs(courierId, "Courier");
        var response = await Client.GetAsync("/api/v1/couriers/me/deliveries", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var delivery = json.RootElement.EnumerateArray().Should().ContainSingle().Subject;
        delivery.GetProperty("orderId").GetGuid().Should().Be(mine.Id);
        delivery.GetProperty("restaurantAddress").GetString().Should().Be("Berlin Pickup Street 1");
        delivery.GetProperty("customerAddress").GetString().Should().Be("Berlin Drop Street 9");
    }

    private static CustomerOrder ReadyOrder(Guid restaurantId)
    {
        var order = new CustomerOrder(Guid.NewGuid(), restaurantId, "Pickup Point", "Berlin Drop Street 9", 52.52, 13.40);
        order.AddOrderItem(1, 12m, Guid.NewGuid(), "Curry");
        order.MarkPaymentAsSucceeded();
        order.StartPreparing();
        order.TransitionToReadyForPickup();
        return order;
    }
}
