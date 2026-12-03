using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Persistence;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;

namespace OrderFlow.IntegrationTests.Features.Orders;

public class CancelOrderTests : BaseIntegrationTest
{
    private readonly Guid _customerId = Guid.NewGuid();

    public CancelOrderTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task Customer_CanCancelAnUnpaidOrder()
    {
        var order = await SeedOrderAsync(paid: false);
        ActAs(_customerId, "Customer");

        var response = await Client.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var saved = await LoadAsync(order.Id);
        saved.Status.Should().Be(OrderStatus.Cancelled);
        saved.CancelledAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Customer_CannotCancelAPaidOrder()
    {
        var order = await SeedOrderAsync(paid: true);
        ActAs(_customerId, "Customer");

        var response = await Client.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await LoadAsync(order.Id)).Status.Should().Be(OrderStatus.Created);
    }

    [Fact]
    public async Task AnotherCustomer_CannotCancelTheOrder()
    {
        var order = await SeedOrderAsync(paid: false);
        ActAs(Guid.NewGuid(), "Customer");

        var response = await Client.PostAsync($"/api/v1/orders/{order.Id}/cancel", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await LoadAsync(order.Id)).Status.Should().Be(OrderStatus.Created);
    }

    [Fact]
    public async Task Cancel_AnUnknownOrder_ShouldReturn404()
    {
        ActAs(_customerId, "Customer");

        var response = await Client.PostAsync($"/api/v1/orders/{Guid.NewGuid()}/cancel", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<CustomerOrder> SeedOrderAsync(bool paid)
    {
        var order = new CustomerOrder(_customerId, Guid.NewGuid(), "Pasta House", "Berlin Wedding", 52.55, 13.36);
        if (paid)
            order.MarkPaymentAsSucceeded();
        await SeedAsync(order);
        return order;
    }

    private async Task<CustomerOrder> LoadAsync(Guid id)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.CustomerOrders.AsNoTracking().SingleAsync(o => o.Id == id, Ct);
    }
}
