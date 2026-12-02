using FluentAssertions;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;

namespace OrderFlow.UnitTests.Domain
{
    public class CustomerOrderPaymentTests
    {
        private static CustomerOrder CreateOrder() => new(
            customerUserId: Guid.NewGuid(),
            restaurantId: Guid.NewGuid(),
            restaurantName: "Sushi Bar",
            customerAddress: "Berlin Kreuzberg",
            customerLatitude: 52.4990,
            customerLongitude: 13.4030);

        [Fact]
        public void MarkPaymentAsSucceeded_OnCancelledOrder_ShouldKeepOrderCancelled_AndMarkRefundRequired()
        {
            // Arrange: the customer cancels while the payment is still being processed
            var order = CreateOrder();
            order.Cancel();

            // Act: a moment later the payment provider says the money was taken
            order.MarkPaymentAsSucceeded();

            // Assert: the order must stay cancelled, and we must remember to give the money back
            order.Status.Should().Be(OrderStatus.Cancelled);
            order.Payment.Should().Be(PaymentStatus.RefundRequired);
        }

        [Fact]
        public void MarkPaymentAsSucceeded_OnNormalOrder_ShouldMarkPaymentSucceeded()
        {
            var order = CreateOrder();

            order.MarkPaymentAsSucceeded();

            order.Status.Should().Be(OrderStatus.Created);
            order.Payment.Should().Be(PaymentStatus.Succeeded);
        }
    }
}
