using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Features.Orders;

public class OrderStatusNotificationTests : BaseIntegrationTest
{
    private readonly RecordingNotificationService _notifications;

    public OrderStatusNotificationTests(IntegrationTestWebFactory factory) : base(factory)
    {
        _notifications = factory.Services.GetRequiredService<RecordingNotificationService>();
    }

    [Fact]
    public async Task FullFlow_ShouldNotifyTheCustomerOnEveryStep_AndTheRestaurantOnDelivery()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var courierId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var restaurant = new Restaurant(ownerId, "Live Updates Grill", "Berlin Neukölln", 52.48, 13.43);
        var courier = new Courier(courierId, "Live Rider", VehicleType.Bicycle);
        courier.ToggleAvailability();
        var order = new CustomerOrder(customerId, restaurant.Id, restaurant.Name, "Berlin Mitte 5", 52.52, 13.40);
        order.AddOrderItem(1, 9.5m, Guid.NewGuid(), "Grill Plate");
        order.MarkPaymentAsSucceeded();
        await SeedAsync(restaurant, courier, order);

        ActAs(ownerId, "Owner");
        (await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/preparing", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/ready-for-pickup", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        ActAs(courierId, "Courier");
        (await Client.PostAsync($"/api/v1/couriers/orders/{order.Id}/accept", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.PostAsync($"/api/v1/couriers/orders/{order.Id}/pickup", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        // "Picked up" goes through the outbox and a consumer, so it arrives a moment later.
        await WaitUntilAsync(() => CustomerStatuses(order.Id, customerId).Contains(OrderStatus.OutForDelivery), ct);

        (await Client.PostAsync($"/api/v1/couriers/orders/{order.Id}/complete", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        CustomerStatuses(order.Id, customerId).Should().Equal(
            OrderStatus.Preparing,
            OrderStatus.ReadyForPickup,   // ready, finding a courier
            OrderStatus.ReadyForPickup,   // a courier accepted the job
            OrderStatus.OutForDelivery,
            OrderStatus.Delivered);

        _notifications.SentFor(order.Id)
            .Should().ContainSingle(n => n.Target == "Restaurant" && n.TargetId == restaurant.Id && n.Status == OrderStatus.Delivered);

        // The customer can also see the whole timeline in the order details.
        ActAs(customerId, "Customer");
        using var json = JsonDocument.Parse(await Client.GetStringAsync($"/api/v1/orders/{order.Id}", ct));
        var timeline = json.RootElement.GetProperty("timeline");
        foreach (var step in new[] { "paidAtUtc", "acceptedAtUtc", "readyAtUtc", "courierAssignedAtUtc", "pickedUpAtUtc", "deliveredAtUtc" })
            timeline.GetProperty(step).ValueKind.Should().Be(JsonValueKind.String, $"{step} should be set");
        timeline.GetProperty("cancelledAtUtc").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Reject_ShouldTellTheCustomer_TheOrderWasCancelled()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var restaurant = new Restaurant(ownerId, "Closed Kitchen", "Berlin Pankow", 52.57, 13.40);
        var order = new CustomerOrder(customerId, restaurant.Id, restaurant.Name, "Berlin Mitte 6", 52.52, 13.40);
        order.AddOrderItem(1, 7m, Guid.NewGuid(), "Soup");
        order.MarkPaymentAsSucceeded();
        await SeedAsync(restaurant, order);

        ActAs(ownerId, "Owner");
        (await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/reject", null, ct)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        CustomerStatuses(order.Id, customerId).Should().Equal(OrderStatus.Cancelled);
    }

    private List<OrderStatus?> CustomerStatuses(Guid orderId, Guid customerId) =>
        _notifications.SentFor(orderId)
            .Where(n => n.Target == "Customer" && n.TargetId == customerId)
            .Select(n => n.Status)
            .ToList();

    private static async Task WaitUntilAsync(Func<bool> condition, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The expected notification did not arrive in time.");
            await Task.Delay(100, ct);
        }
    }
}
