namespace OrderFlow.Domain.Enums
{
    public enum PaymentStatus
    {
        Pending,
        Succeeded,
        Failed,
        // The money was taken, but the order was already cancelled, so it must be given back.
        RefundRequired
    }
}
