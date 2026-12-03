using FluentAssertions;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Domain.Exceptions.CustomerOrder;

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

        [Fact]
        public void EachStep_ShouldRecordWhenItHappened()
        {
            var courierId = Guid.NewGuid();
            var before = DateTime.UtcNow;
            var order = CreateOrder();

            order.MarkPaymentAsSucceeded();
            order.StartPreparing();
            order.TransitionToReadyForPickup();
            order.AssignCourier(courierId);
            order.TransitionToOutForDelivery(courierId);
            order.TransitionToDelivered(courierId);

            new[] { order.PaidAt, order.AcceptedAt, order.ReadyAt, order.CourierAssignedAt, order.PickedUpAt, order.DeliveredAt }
                .Should().AllSatisfy(t => t.Should().NotBeNull().And.BeOnOrAfter(before));
            order.CancelledAt.Should().BeNull();
        }

        [Fact]
        public void Cancel_ShouldRecordCancelledAt()
        {
            var order = CreateOrder();

            order.Cancel();

            order.CancelledAt.Should().NotBeNull();
            order.PaidAt.Should().BeNull();
        }

        [Fact]
        public void Reject_OnPaidOrder_ShouldCancelOrder_AndMarkRefundRequired()
        {
            var order = CreateOrder();
            order.MarkPaymentAsSucceeded();

            order.Reject();

            order.Status.Should().Be(OrderStatus.Cancelled);
            order.Payment.Should().Be(PaymentStatus.RefundRequired);
        }

        [Fact]
        public void Reject_OnUnpaidOrder_ShouldThrow()
        {
            var order = CreateOrder();

            var act = () => order.Reject();

            act.Should().Throw<OrderStateException>();
            order.Status.Should().Be(OrderStatus.Created);
        }

        [Fact]
        public void Reject_AfterPreparingStarted_ShouldThrow()
        {
            var order = CreateOrder();
            order.MarkPaymentAsSucceeded();
            order.StartPreparing();

            var act = () => order.Reject();

            act.Should().Throw<OrderStateException>();
            order.Status.Should().Be(OrderStatus.Preparing);
            order.Payment.Should().Be(PaymentStatus.Succeeded);
        }
    }
}
