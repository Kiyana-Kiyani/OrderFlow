using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Features.Orders.UpdatePaymentStatus;
using OrderFlow.Domain.Entities;
using OrderFlow.Domain.Enums;
using OrderFlow.Infrastructure.Persistence;

namespace OrderFlow.UnitTests.Features.Orders
{
    public class UpdatePaymentStatusCommandHandlerTests : IAsyncDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly Mock<IOrderNotificationService> _notificationMock = new();
        private readonly UpdatePaymentStatusCommandHandler _handler;

        public UpdatePaymentStatusCommandHandlerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"OrderFlow_UpdatePayment_{Guid.NewGuid()}")
                .Options;

            _dbContext = new ApplicationDbContext(options);
            _handler = new UpdatePaymentStatusCommandHandler(
                Mock.Of<ILogger<UpdatePaymentStatusCommandHandler>>(),
                _dbContext,
                _notificationMock.Object);
        }

        [Fact]
        public async Task PaymentSucceeded_ForCancelledOrder_ShouldNotSendOrderToRestaurant()
        {
            var ct = TestContext.Current.CancellationToken;

            // Arrange: the customer cancelled before the payment result arrived
            var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Sushi Bar", "Berlin", 52.5, 13.4);
            order.Cancel();
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            // Act
            await _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: true), ct);

            // Assert: the kitchen must not start cooking a cancelled order
            _notificationMock.Verify(
                n => n.NotifyRestaurantOfNewOrderAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>()),
                Times.Never);

            var saved = await _dbContext.CustomerOrders.SingleAsync(o => o.Id == order.Id, ct);
            saved.Status.Should().Be(OrderStatus.Cancelled);
            saved.Payment.Should().Be(PaymentStatus.RefundRequired);
        }

        [Fact]
        public async Task PaymentSucceeded_ForNormalOrder_ShouldSendOrderToRestaurant()
        {
            var ct = TestContext.Current.CancellationToken;

            var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Sushi Bar", "Berlin", 52.5, 13.4);
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            await _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: true), ct);

            _notificationMock.Verify(
                n => n.NotifyRestaurantOfNewOrderAsync(order.RestaurantId, order.Id, order.TotalAmount),
                Times.Once);
            _notificationMock.Verify(
                n => n.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, OrderStatus.Created, It.IsAny<string>()),
                Times.Once);
        }

        [Fact]
        public async Task PaymentFailed_ShouldTellTheCustomer_TheOrderWasCancelled()
        {
            var ct = TestContext.Current.CancellationToken;

            var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Sushi Bar", "Berlin", 52.5, 13.4);
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            await _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: false), ct);

            _notificationMock.Verify(
                n => n.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, OrderStatus.Cancelled, It.IsAny<string>()),
                Times.Once);
            _notificationMock.Verify(
                n => n.NotifyRestaurantOfNewOrderAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>()),
                Times.Never);
        }

        [Fact]
        public async Task DuplicatePaymentSucceeded_ShouldBeIgnored_AndNotifyTheRestaurantOnlyOnce()
        {
            var ct = TestContext.Current.CancellationToken;

            var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Sushi Bar", "Berlin", 52.5, 13.4);
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            // RabbitMQ delivers "at least once", so the same result can arrive twice.
            await _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: true), ct);
            var secondDelivery = () => _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: true), ct);

            await secondDelivery.Should().NotThrowAsync("a duplicate message must not fault and end in the error queue");
            _notificationMock.Verify(
                n => n.NotifyRestaurantOfNewOrderAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>()),
                Times.Once);
        }

        [Fact]
        public async Task DuplicatePaymentFailed_ShouldBeIgnored()
        {
            var ct = TestContext.Current.CancellationToken;

            var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Sushi Bar", "Berlin", 52.5, 13.4);
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            await _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: false), ct);
            var secondDelivery = () => _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: false), ct);

            await secondDelivery.Should().NotThrowAsync();
            (await _dbContext.CustomerOrders.SingleAsync(o => o.Id == order.Id, ct)).Payment.Should().Be(PaymentStatus.Failed);
        }

        [Fact]
        public async Task PaymentSucceeded_ShouldNotifyTheRestaurant_OnlyAfterTheOrderIsSaved()
        {
            var ct = TestContext.Current.CancellationToken;

            var order = new CustomerOrder(Guid.NewGuid(), Guid.NewGuid(), "Sushi Bar", "Berlin", 52.5, 13.4);
            _dbContext.CustomerOrders.Add(order);
            await _dbContext.SaveChangesAsync(ct);

            // If the save fails after the notification, the kitchen sees an order that was never paid.
            bool? hadUnsavedChanges = null;
            _notificationMock
                .Setup(n => n.NotifyRestaurantOfNewOrderAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<decimal>()))
                .Callback(() => hadUnsavedChanges = _dbContext.ChangeTracker.HasChanges())
                .Returns(Task.CompletedTask);

            await _handler.Handle(new UpdatePaymentStatusCommand(order.Id, IsSucceeded: true), ct);

            hadUnsavedChanges.Should().BeFalse("the notification must be sent after SaveChanges");
        }

        public async ValueTask DisposeAsync() => await _dbContext.DisposeAsync();
    }
}
