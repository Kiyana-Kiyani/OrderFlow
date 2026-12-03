using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Orders.Common
{
    public record OrderDetailsDto(
        Guid OrderId,
        Guid CustomerUserId,
        Guid RestaurantId,
        string RestaurantName,
        OrderStatus Status,
        PaymentStatus Payment,
        decimal TotalAmount,
        DateTime CreatedAtUtc,
        string CustomerAddress,
        double CustomerLatitude,
        double CustomerLongitude,
        Guid? CourierUserId,
        IReadOnlyList<OrderItemDto> Items
    );
}
