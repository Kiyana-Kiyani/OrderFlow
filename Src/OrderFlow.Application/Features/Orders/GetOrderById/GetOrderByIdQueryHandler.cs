using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Features.Orders.Common;

namespace OrderFlow.Application.Features.Orders.GetOrderById
{
    public class GetOrderByIdQueryHandler : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;

        public GetOrderByIdQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
        }

        public async Task<OrderDetailsDto> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            var order = await _dbContext.CustomerOrders.AsNoTracking()
                .Where(o => o.Id == request.OrderId)
                .Select(x => new OrderDetailsDto(
                    x.Id,
                    x.CustomerUserId,
                    x.RestaurantId,
                    x.RestaurantName,
                    x.Status,
                    x.Payment,
                    x.TotalAmount,
                    x.CreatedAt,
                    x.CustomerAddress,
                    x.CustomerLatitude,
                    x.CustomerLongitude,
                    x.CourierUserId == Guid.Empty ? null : x.CourierUserId,
                    new OrderTimelineDto(x.PaidAt, x.AcceptedAt, x.ReadyAt, x.CourierAssignedAt, x.PickedUpAt, x.DeliveredAt, x.CancelledAt),
                    x.OrderItems.Select(i => new OrderItemDto(
                        i.MenuItemId,
                        i.MenuItemName,
                        i.Quantity,
                        i.UnitPrice,
                        i.LineTotal)).ToList()))
                .FirstOrDefaultAsync(cancellationToken);

            if (order is null || !await CanSeeAsync(order, cancellationToken))
                throw new NotFoundException("Order", request.OrderId);

            return order;
        }
        private async Task<bool> CanSeeAsync(OrderDetailsDto order, CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId;

            if (order.CustomerUserId == userId || order.CourierUserId == userId || _currentUser.Roles.Contains("Admin"))
                return true;

            return await _dbContext.Restaurants
                .AnyAsync(r => r.Id == order.RestaurantId && r.OwnerUserId == userId, cancellationToken);
        }
    }
}
