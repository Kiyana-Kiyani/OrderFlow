using MediatR;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Couriers.GetMyDeliveries
{
    public record GetMyDeliveriesQuery : IRequest<IReadOnlyList<DeliveryDto>>;

    public record DeliveryDto(
        Guid OrderId,
        OrderStatus Status,
        string RestaurantName,
        string RestaurantAddress,
        double RestaurantLatitude,
        double RestaurantLongitude,
        string CustomerAddress,
        double CustomerLatitude,
        double CustomerLongitude,
        decimal TotalAmount,
        DateTime CreatedAtUtc);
}
