using MediatR;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application.Features.Orders.GetMyOrders
{
    public class GetMyOrdersQueryHandler : IRequestHandler<GetMyOrdersQuery, PagedResult<OrderSummaryDto>>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;

        public GetMyOrdersQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
        }

        public async Task<PagedResult<OrderSummaryDto>> Handle(GetMyOrdersQuery request, CancellationToken cancellationToken)
        {
            return await _dbContext.CustomerOrders
                .Where(o => o.CustomerUserId == _currentUser.UserId)
                .OrderByDescending(o => o.CreatedAt)
                .ThenBy(o => o.Id) // a stable order, so no order shows up on two pages
                .Select(x => new OrderSummaryDto(
                    x.Id,
                    x.RestaurantId,
                    x.RestaurantName,
                    x.Status,
                    x.TotalAmount,
                    x.CreatedAt))
                .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
        }
    }
}
