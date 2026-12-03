using OrderFlow.Application.Abstractions;
using OrderFlow.Domain.Enums;
using System.Collections.Concurrent;

namespace OrderFlow.IntegrationTests.Fixtures
{
    // Replaces the SignalR notifier in tests, so a test can check which live messages were sent.
    public class RecordingNotificationService : IOrderNotificationService
    {
        public record SentNotification(string Target, Guid TargetId, Guid OrderId, OrderStatus? Status);

        private readonly ConcurrentQueue<SentNotification> _sent = new();

        public IReadOnlyList<SentNotification> SentFor(Guid orderId) =>
            _sent.Where(n => n.OrderId == orderId).ToList();

        public Task NotifyRestaurantOfNewOrderAsync(Guid restaurantId, Guid orderId, decimal totalAmount)
        {
            _sent.Enqueue(new SentNotification("Restaurant", restaurantId, orderId, null));
            return Task.CompletedTask;
        }

        public Task NotifyRestaurantOfOrderStatusAsync(Guid restaurantId, Guid orderId, OrderStatus status)
        {
            _sent.Enqueue(new SentNotification("Restaurant", restaurantId, orderId, status));
            return Task.CompletedTask;
        }

        public Task NotifyCustomerOfOrderStatusAsync(Guid customerId, Guid orderId, OrderStatus status, string message)
        {
            _sent.Enqueue(new SentNotification("Customer", customerId, orderId, status));
            return Task.CompletedTask;
        }
    }
}
