using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Security.Authorization;

namespace OrderFlow.Application.Features.Restaurant.RejectOrder
{
    public class RejectOrderCommandHandler : IRequestHandler<RejectOrderCommand>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;
        private readonly IAuthorizationService _authorizationService;
        private readonly IOrderNotificationService _notificationService;
        private readonly ILogger<RejectOrderCommandHandler> _logger;

        public RejectOrderCommandHandler(IApplicationDbContext dbContext, ICurrentUser currentUser,
            IAuthorizationService authorizationService, IOrderNotificationService notificationService,
            ILogger<RejectOrderCommandHandler> logger)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
            _authorizationService = authorizationService;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task Handle(RejectOrderCommand request, CancellationToken cancellationToken)
        {
            var order = await _dbContext.CustomerOrders
                .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
                ?? throw new NotFoundException("Order", request.OrderId);

            var restaurant = await _dbContext.Restaurants.AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == order.RestaurantId, cancellationToken)
                ?? throw new NotFoundException("Restaurant", order.RestaurantId);

            var authorization = await _authorizationService.AuthorizeAsync(_currentUser.User, restaurant, new ResourceOwnerRequirement());
            if (!authorization.Succeeded)
            {
                _logger.LogWarning("User {UserId} tried to reject Order {OrderId} of a restaurant they don't own.",
                    _currentUser.UserId, order.Id);
                throw new ForbiddenException("You can only manage orders of your own restaurant.");
            }

            order.Reject();

            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogWarning("Order {OrderId} was rejected by the restaurant. A refund is required. Reason: {Reason}",
                order.Id, request.Reason);

            // Notify only after the save, so the customer never hears about a change that was not stored.
            var message = string.IsNullOrWhiteSpace(request.Reason)
                ? "The restaurant could not accept your order. Your money will be refunded."
                : $"The restaurant could not accept your order: {request.Reason.Trim()}. Your money will be refunded.";

            await _notificationService.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, order.Status.ToString(), message);
        }
    }
}
