using MediatR;
using OrderFlow.Application.Common.Models;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Restaurant.GetRestaurantOrders
{
    public record GetRestaurantOrdersQuery(
        Guid RestaurantId,
        OrderStatus? Status = null,
        int Page = 1,
        int PageSize = PagingExtensions.DefaultPageSize)
        : IRequest<PagedResult<RestaurantOrderDto>>, IPagedQuery;

    public record RestaurantOrderDto(
        Guid OrderId,
        OrderStatus Status,
        PaymentStatus Payment,
        decimal TotalAmount,
        int ItemCount,
        string CustomerAddress,
        Guid? CourierUserId,
        DateTime CreatedAtUtc);
}
