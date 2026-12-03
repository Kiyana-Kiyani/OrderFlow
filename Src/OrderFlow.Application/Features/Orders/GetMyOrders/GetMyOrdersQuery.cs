using MediatR;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application.Features.Orders.GetMyOrders
{
    public record GetMyOrdersQuery(int Page = 1, int PageSize = PagingExtensions.DefaultPageSize)
        : IRequest<PagedResult<OrderSummaryDto>>, IPagedQuery;
}
