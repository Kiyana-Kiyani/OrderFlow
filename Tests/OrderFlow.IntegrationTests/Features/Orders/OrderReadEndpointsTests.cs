using FluentAssertions;
using OrderFlow.Domain.Entities;
using OrderFlow.IntegrationTests.Fixtures;
using System.Net;
using System.Text.Json;

namespace OrderFlow.IntegrationTests.Features.Orders;

public class OrderReadEndpointsTests : BaseIntegrationTest
{
    public OrderReadEndpointsTests(IntegrationTestWebFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task MyOrders_ShouldReturnOnePage_WithTotalCount()
    {
        var ct = TestContext.Current.CancellationToken;
        var customerId = Guid.NewGuid();
        await SeedAsync(NewOrder(customerId), NewOrder(customerId), NewOrder(customerId), NewOrder(Guid.NewGuid()));

        ActAs(customerId, "Customer");
        var response = await Client.GetAsync("/api/v1/orders/my-orders?page=1&pageSize=2", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = await ReadJsonAsync(response, ct);
        json.RootElement.GetProperty("items").GetArrayLength().Should().Be(2);
        json.RootElement.GetProperty("totalCount").GetInt32().Should().Be(3, "only this customer's orders count");
        json.RootElement.GetProperty("totalPages").GetInt32().Should().Be(2);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    public async Task MyOrders_ShouldReturn400_ForInvalidPaging(string queryString)
    {
        ActAs(Guid.NewGuid(), "Customer");

        var response = await Client.GetAsync($"/api/v1/orders/my-orders?{queryString}", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task OrderDetails_ShouldSendEnumsAsText()
    {
        var ct = TestContext.Current.CancellationToken;
        var customerId = Guid.NewGuid();
        var order = NewOrder(customerId);
        await SeedAsync(order);

        ActAs(customerId, "Customer");
        var response = await Client.GetAsync($"/api/v1/orders/{order.Id}", ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = await ReadJsonAsync(response, ct);
        json.RootElement.GetProperty("status").GetString().Should().Be("Created");
        json.RootElement.GetProperty("payment").GetString().Should().Be("Pending");
        json.RootElement.GetProperty("customerAddress").GetString().Should().Be("Berlin Mitte 1");
    }

    [Fact]
    public async Task OrderDetails_ShouldSendTimesAsUtc_WithTheZSuffix()
    {
        var ct = TestContext.Current.CancellationToken;
        var customerId = Guid.NewGuid();
        var order = NewOrder(customerId);
        order.MarkPaymentAsSucceeded();
        await SeedAsync(order);

        ActAs(customerId, "Customer");
        using var json = await ReadJsonAsync(await Client.GetAsync($"/api/v1/orders/{order.Id}", ct), ct);

        json.RootElement.GetProperty("createdAtUtc").GetString().Should().EndWith("Z");
        json.RootElement.GetProperty("timeline").GetProperty("paidAtUtc").GetString().Should().EndWith("Z");
    }

    [Fact]
    public async Task OrderDetails_ShouldBeVisible_ToTheRestaurantOwner_AndTheAssignedCourier()
    {
        var ct = TestContext.Current.CancellationToken;
        var ownerId = Guid.NewGuid();
        var courierId = Guid.NewGuid();
        var restaurant = new Restaurant(ownerId, "Details Diner", "Berlin Moabit", 52.53, 13.34);
        var order = NewOrder(Guid.NewGuid(), restaurant.Id);
        order.MarkPaymentAsSucceeded();
        order.StartPreparing();
        order.TransitionToReadyForPickup();
        order.AssignCourier(courierId);
        await SeedAsync(restaurant, order);

        ActAs(ownerId, "Owner");
        (await Client.GetAsync($"/api/v1/orders/{order.Id}", ct)).StatusCode.Should().Be(HttpStatusCode.OK);

        ActAs(courierId, "Courier");
        (await Client.GetAsync($"/api/v1/orders/{order.Id}", ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("Customer")]
    [InlineData("Owner")]
    [InlineData("Courier")]
    public async Task OrderDetails_ShouldReturn404_ForUsersWithNoLinkToTheOrder(string role)
    {
        var ct = TestContext.Current.CancellationToken;
        var restaurant = new Restaurant(Guid.NewGuid(), "Private Diner", "Berlin Wedding", 52.55, 13.36);
        var order = NewOrder(Guid.NewGuid(), restaurant.Id);
        await SeedAsync(restaurant, order);

        ActAs(Guid.NewGuid(), role);
        var response = await Client.GetAsync($"/api/v1/orders/{order.Id}", ct);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static CustomerOrder NewOrder(Guid customerId, Guid? restaurantId = null)
    {
        var order = new CustomerOrder(customerId, restaurantId ?? Guid.NewGuid(), "Read Test Bistro", "Berlin Mitte 1", 52.52, 13.40);
        order.AddOrderItem(2, 6.5m, Guid.NewGuid(), "Falafel");
        return order;
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response, CancellationToken ct) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
}
