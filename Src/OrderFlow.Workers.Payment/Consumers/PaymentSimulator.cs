namespace OrderFlow.Worker.Payment.Consumers
{
    // Fake payment provider. The result depends only on the order id, so when RabbitMQ delivers
    // the same OrderPlaced message again, the worker gives the same answer (about 90% approved).
    public static class PaymentSimulator
    {
        public static bool IsApproved(Guid orderId) => orderId.ToByteArray()[0] % 10 != 0;
    }
}
