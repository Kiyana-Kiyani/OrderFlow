using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Couriers.GetMyDeliveries
{
    public class GetMyDeliveriesQueryHandler : IRequestHandler<GetMyDeliveriesQuery, IReadOnlyList<DeliveryDto>>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;

        public GetMyDeliveriesQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
        }

        public async Task<IReadOnlyList<DeliveryDto>> Handle(GetMyDeliveriesQuery request, CancellationToken cancellationToken)
        {
            var courierId = _currentUser.UserId;

            return await (
                from order in _dbContext.CustomerOrders.AsNoTracking()
                join restaurant in _dbContext.Restaurants.AsNoTracking() on order.RestaurantId equals restaurant.Id
                where order.CourierUserId == courierId
                      && (order.Status == OrderStatus.ReadyForPickup || order.Status == OrderStatus.OutForDelivery)
                orderby order.CreatedAt
                select new DeliveryDto(
                    order.Id,
                    order.Status,
                    order.RestaurantName,
                    restaurant.Address,
                    restaurant.Latitude,
                    restaurant.Longitude,
                    order.CustomerAddress,
                    order.CustomerLatitude,
                    order.CustomerLongitude,
                    order.TotalAmount,
                    order.CreatedAt))
                .ToListAsync(cancellationToken);
        }
    }
}
