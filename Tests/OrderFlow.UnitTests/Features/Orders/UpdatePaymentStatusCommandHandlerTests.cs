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
        }

        public async ValueTask DisposeAsync() => await _dbContext.DisposeAsync();
    }
}
