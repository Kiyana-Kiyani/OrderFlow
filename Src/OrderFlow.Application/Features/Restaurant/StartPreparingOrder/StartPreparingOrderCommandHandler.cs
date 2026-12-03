using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Security.Authorization;

namespace OrderFlow.Application.Features.Restaurant.StartPreparingOrder;

public class StartPreparingOrderCommandHandler : IRequestHandler<StartPreparingOrderCommand, StartPreparingOrderResponse>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuthorizationService _authorizationService;
    private readonly IOrderNotificationService _notificationService;
    private readonly ILogger<StartPreparingOrderCommandHandler> _logger;

    public StartPreparingOrderCommandHandler(IApplicationDbContext dbContext, ICurrentUser currentUser,
        IAuthorizationService authorizationService, IOrderNotificationService notificationService,
        ILogger<StartPreparingOrderCommandHandler> logger)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _authorizationService = authorizationService;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<StartPreparingOrderResponse> Handle(StartPreparingOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.CustomerOrders
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

        if (order is null)
            throw new NotFoundException("Order", request.OrderId);

        // Only the owner of the order's restaurant (or an Admin) may start preparing it.
        var restaurant = await _dbContext.Restaurants.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == order.RestaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant", order.RestaurantId);

        var authorization = await _authorizationService.AuthorizeAsync(_currentUser.User, restaurant, new ResourceOwnerRequirement());
        if (!authorization.Succeeded)
        {
            _logger.LogWarning("User {UserId} tried to start preparing Order {OrderId} of a restaurant they don't own.",
                _currentUser.UserId, order.Id);
            throw new ForbiddenException("You can only manage orders of your own restaurant.");
        }

        order.StartPreparing();

        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} was successfully accepted by the restaurant.", order.Id);

        await _notificationService.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, order.Status,
            "The restaurant accepted your order and is preparing it.");

        return new StartPreparingOrderResponse(true);
    }
}
