using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions;
using OrderFlow.Contracts.Hubs;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Infrastructure.Notifications
{
    public class OrderNotificationService : IOrderNotificationService
    {
        private readonly IHubContext<OrderHub> _hubContext;
        private readonly ILogger<OrderNotificationService> _logger;

        public OrderNotificationService(IHubContext<OrderHub> hubContext, ILogger<OrderNotificationService> logger)
        {
            _hubContext = hubContext;
            _logger = logger;
        }

        public Task NotifyRestaurantOfNewOrderAsync(Guid restaurantId, Guid orderId, decimal totalAmount) =>
            SendAsync($"Restaurant_{restaurantId}", "ReceiveNewOrder",
                new { OrderId = orderId, TotalAmount = totalAmount }, orderId);

        public Task NotifyRestaurantOfOrderStatusAsync(Guid restaurantId, Guid orderId, OrderStatus status) =>
            SendAsync($"Restaurant_{restaurantId}", "ReceiveOrderStatusUpdate",
                new { OrderId = orderId, Status = status.ToString() }, orderId);

        public Task NotifyCustomerOfOrderStatusAsync(Guid customerId, Guid orderId, OrderStatus status, string message) =>
            SendAsync($"Customer_{customerId}", "ReceiveStatusUpdate",
                new { OrderId = orderId, Status = status.ToString(), Message = message }, orderId);

        private async Task SendAsync(string group, string method, object payload, Guid orderId)
        {
            try
            {
                await _hubContext.Clients.Group(group).SendAsync(method, payload);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not send {Method} for Order {OrderId} to {Group}.", method, orderId, group);
            }
        }
    }
}
