using MassTransit;
using OrderFlow.Application.Abstractions;
using OrderFlow.Contracts.IntegrationEvents;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Infrastructure.Consumers
{
    public class OrderPickedUpConsumer : IConsumer<OrderPickedUpIntegrationEvent>
    {
        private readonly IOrderNotificationService _notificationService;

        public OrderPickedUpConsumer(IOrderNotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public async Task Consume(ConsumeContext<OrderPickedUpIntegrationEvent> context)
        {
            var message = context.Message;

            await _notificationService.NotifyCustomerOfOrderStatusAsync(
                customerId: message.CustomerId,
                orderId: message.OrderId,
                status: OrderStatus.OutForDelivery,
                message: "Your courier picked up the order and is on the way to you.");
        }
    }
}
