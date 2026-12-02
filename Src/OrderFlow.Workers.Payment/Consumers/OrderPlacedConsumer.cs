using MassTransit;
using OrderFlow.Contracts.IntegrationEvents;

namespace OrderFlow.Worker.Payment.Consumers
{
    public class OrderPlacedConsumer : IConsumer<OrderPlacedIntegrationEvent>
    {
        private readonly ILogger<OrderPlacedConsumer> _logger;

        public OrderPlacedConsumer(ILogger<OrderPlacedConsumer> logger)
        {
            _logger = logger;
        }
        public async Task Consume(ConsumeContext<OrderPlacedIntegrationEvent> context)
        {
            var message = context.Message;

            // Pretend to call a payment provider. Stop waiting if the worker shuts down.
            await Task.Delay(2000, context.CancellationToken);

            // Not random: a redelivered message must not give a different result (Succeeded AND Failed).
            bool paymentSuccess = PaymentSimulator.IsApproved(message.OrderId);

            if (paymentSuccess)
            {
                _logger.LogInformation("Payment successful for Order {OrderId}!", message.OrderId);
                await context.Publish(PaymentSucceededIntegrationEvent.CreateNew(message.OrderId));
            }
            else
            {
                _logger.LogWarning("Payment failed for Order {OrderId}.", message.OrderId);
                await context.Publish(PaymentFailedIntegrationEvent.CreateNew(message.OrderId, "Declined by bank."));
            }
        }
    }
}


