using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Common.Models;
using OrderFlow.Application.Security.Authorization;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Restaurant.GetRestaurantOrders
{
    public class GetRestaurantOrdersQueryHandler : IRequestHandler<GetRestaurantOrdersQuery, PagedResult<RestaurantOrderDto>>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;
        private readonly IAuthorizationService _authorizationService;

        public GetRestaurantOrdersQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser,
            IAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
            _authorizationService = authorizationService;
        }

        public async Task<PagedResult<RestaurantOrderDto>> Handle(GetRestaurantOrdersQuery request, CancellationToken cancellationToken)
        {
            var restaurant = await _dbContext.Restaurants.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == request.RestaurantId, cancellationToken)
                ?? throw new NotFoundException("Restaurant", request.RestaurantId);

            var authorization = await _authorizationService.AuthorizeAsync(_currentUser.User, restaurant, new ResourceOwnerRequirement());
            if (!authorization.Succeeded)
                throw new ForbiddenException("You can only see orders of your own restaurant.");

            var query = _dbContext.CustomerOrders.AsNoTracking()
                .Where(o => o.RestaurantId == request.RestaurantId
                    && (o.Payment == PaymentStatus.Succeeded || o.Payment == PaymentStatus.RefundRequired));

            if (request.Status is not null)
                query = query.Where(o => o.Status == request.Status);

            return await query
                .OrderByDescending(o => o.CreatedAt)
                .ThenBy(o => o.Id)
                .Select(o => new RestaurantOrderDto(
                    o.Id,
                    o.Status,
                    o.Payment,
                    o.TotalAmount,
                    o.OrderItems.Sum(i => i.Quantity),
                    o.CustomerAddress,
                    o.CourierUserId == Guid.Empty ? null : o.CourierUserId,
                    o.CreatedAt))
                .ToPagedResultAsync(request.Page, request.PageSize, cancellationToken);
        }
    }
}
