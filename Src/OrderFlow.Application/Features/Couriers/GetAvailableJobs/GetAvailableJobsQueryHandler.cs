using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Abstractions;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Couriers.GetAvailableJobs
{
    public class GetAvailableJobsQueryHandler : IRequestHandler<GetAvailableJobsQuery, IReadOnlyList<AvailableJobDto>>
    {
        private readonly IApplicationDbContext _dbContext;

        public GetAvailableJobsQueryHandler(IApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IReadOnlyList<AvailableJobDto>> Handle(GetAvailableJobsQuery request, CancellationToken cancellationToken)
        {
            var availableJobs = await (
                from order in _dbContext.CustomerOrders.AsNoTracking()
                join restaurant in _dbContext.Restaurants.AsNoTracking() on order.RestaurantId equals restaurant.Id
                where order.Status == OrderStatus.ReadyForPickup && order.CourierUserId == Guid.Empty
                orderby order.CreatedAt
                select new AvailableJobDto(
                    order.Id,
                    order.RestaurantId,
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

            return availableJobs;
        }
    }
}