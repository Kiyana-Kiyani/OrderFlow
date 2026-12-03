using FluentAssertions;
using MassTransit.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Contracts.IntegrationEvents;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Features.Auth;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace OrderFlow.IntegrationTests.Features.Restaurants;

// An owner may only move orders of their own restaurant. Acting on another restaurant's order is an IDOR.
public class OrderOwnershipTests : BaseIntegrationTest
{
    public OrderOwnershipTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task StartPreparing_ByOwnerOfAnotherRestaurant_ShouldReturn403_AndNotChangeTheOrder()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, order) = await SeedPaidOrderAsync(ownerId: Guid.NewGuid(), ct);

        ActAs(ownerId: Guid.NewGuid());
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/preparing", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await GetStatusAsync(order.Id, ct)).Should().Be(OrderStatus.Created);
    }

    [Fact]
    public async Task StartPreparing_ByTheRestaurantOwner_ShouldReturn204()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var (_, order) = await SeedPaidOrderAsync(ownerId, ct);

        ActAs(ownerId);
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/preparing", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetStatusAsync(order.Id, ct)).Should().Be(OrderStatus.Preparing);
    }

    [Fact]
    public async Task MarkReady_ByOwnerOfAnotherRestaurant_ShouldReturn403_AndNotChangeTheOrder()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, order) = await SeedPreparingOrderAsync(ownerId: Guid.NewGuid(), ct);

        ActAs(ownerId: Guid.NewGuid());
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/ready-for-pickup", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await GetStatusAsync(order.Id, ct)).Should().Be(OrderStatus.Preparing);
    }

    [Fact]
    public async Task MarkReady_ByTheRestaurantOwner_ShouldSendCouriersToTheOrdersOwnRestaurant()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var (restaurant, order) = await SeedPreparingOrderAsync(ownerId, ct);

        // The order id comes from the route only. The client can no longer choose the pickup restaurant.
        ActAs(ownerId);
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/ready-for-pickup", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await GetStatusAsync(order.Id, ct)).Should().Be(OrderStatus.ReadyForPickup);

        var harness = Factory.Services.GetRequiredService<ITestHarness>();
        var published = await harness.Published.Any<OrderReadyForPickupIntegrationEvent>(
            e => e.Context.Message.OrderId == order.Id && e.Context.Message.RestaurantAddress == restaurant.Address, ct);
        published.Should().BeTrue("couriers must be sent to the address of the restaurant that owns the order");
    }

    [Fact]
    public async Task Reject_ByTheRestaurantOwner_ShouldCancelTheOrder_AndMarkRefundRequired()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var (_, order) = await SeedPaidOrderAsync(ownerId, ct);

        ActAs(ownerId);
        var response = await Client.PostAsJsonAsync($"/api/v1/restaurants/orders/{order.Id}/reject", new { Reason = "Out of dough" }, ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var (status, payment) = await GetStatusAndPaymentAsync(order.Id, ct);
        status.Should().Be(OrderStatus.Cancelled);
        payment.Should().Be(PaymentStatus.RefundRequired);
    }

    [Fact]
    public async Task Reject_WithoutABody_ShouldStillWork()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var (_, order) = await SeedPaidOrderAsync(ownerId, ct);

        ActAs(ownerId);
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/reject", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Reject_ByOwnerOfAnotherRestaurant_ShouldReturn403_AndNotChangeTheOrder()
    {
        var ct = TestContext.Current.CancellationToken;
        var (_, order) = await SeedPaidOrderAsync(ownerId: Guid.NewGuid(), ct);

        ActAs(ownerId: Guid.NewGuid());
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/reject", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var (status, payment) = await GetStatusAndPaymentAsync(order.Id, ct);
        status.Should().Be(OrderStatus.Created);
        payment.Should().Be(PaymentStatus.Succeeded);
    }

    [Fact]
    public async Task Reject_AfterPreparingStarted_ShouldReturn400()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var (_, order) = await SeedPreparingOrderAsync(ownerId, ct);

        ActAs(ownerId);
        var response = await Client.PostAsync($"/api/v1/restaurants/orders/{order.Id}/reject", null, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await GetStatusAsync(order.Id, ct)).Should().Be(OrderStatus.Preparing);
    }

    [Fact]
    public async Task Reject_WithTooLongReason_ShouldReturn400()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var (_, order) = await SeedPaidOrderAsync(ownerId, ct);

        ActAs(ownerId);
        var response = await Client.PostAsJsonAsync($"/api/v1/restaurants/orders/{order.Id}/reject", new { Reason = new string('x', 201) }, ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<(OrderStatus, PaymentStatus)> GetStatusAndPaymentAsync(Guid orderId, CancellationToken ct)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var row = await dbContext.CustomerOrders.Where(o => o.Id == orderId)
            .Select(o => new { o.Status, o.Payment }).SingleAsync(ct);
        return (row.Status, row.Payment);
    }

    private void ActAs(Guid ownerId)
    {
        Client.DefaultRequestHeaders.Remove(TestAuthHandler.UserIdHeader);
        Client.DefaultRequestHeaders.Remove(TestAuthHandler.RoleHeader);
        Client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, ownerId.ToString());
        Client.DefaultRequestHeaders.Add(TestAuthHandler.RoleHeader, "Owner");
    }

    private async Task<(Restaurant, CustomerOrder)> SeedPaidOrderAsync(Guid ownerId, CancellationToken ct, bool startPreparing = false)
    {
        var restaurant = new Restaurant(ownerId, "Owner Test Pizza", "Berlin Kreuzberg", 52.49, 13.40, "Pizza");
        var order = new CustomerOrder(Guid.NewGuid(), restaurant.Id, restaurant.Name, "Berlin Mitte", 52.52, 13.40);
        order.AddOrderItem(1, 10m, Guid.NewGuid(), "Margherita");
        order.MarkPaymentAsSucceeded();
        if (startPreparing)
            order.StartPreparing();

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Restaurants.Add(restaurant);
        dbContext.CustomerOrders.Add(order);
        await dbContext.SaveChangesAsync(ct);

        return (restaurant, order);
    }

    private Task<(Restaurant, CustomerOrder)> SeedPreparingOrderAsync(Guid ownerId, CancellationToken ct) =>
        SeedPaidOrderAsync(ownerId, ct, startPreparing: true);

    private async Task<OrderStatus> GetStatusAsync(Guid orderId, CancellationToken ct)
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await dbContext.CustomerOrders.Where(o => o.Id == orderId).Select(o => o.Status).SingleAsync(ct);
    }
}
