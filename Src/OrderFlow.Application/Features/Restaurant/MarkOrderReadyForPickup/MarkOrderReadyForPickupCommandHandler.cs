using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Application.Security.Authorization;
using OrderFlow.Contracts.IntegrationEvents;

namespace OrderFlow.Application.Features.Restaurant.MarkOrderReadyForPickup;

public class MarkOrderReadyForPickupCommandHandler : IRequestHandler<MarkOrderReadyForPickupCommand, MarkOrderReadyForPickupResponse>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<MarkOrderReadyForPickupCommandHandler> _logger;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly IOrderNotificationService _notificationService;

    public MarkOrderReadyForPickupCommandHandler(IApplicationDbContext dbContext, ICurrentUser currentUser,
        IAuthorizationService authorizationService, ILogger<MarkOrderReadyForPickupCommandHandler> logger,
        IPublishEndpoint publishEndpoint, IOrderNotificationService notificationService)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _authorizationService = authorizationService;
        _logger = logger;
        _publishEndpoint = publishEndpoint;
        _notificationService = notificationService;
    }

    public async Task<MarkOrderReadyForPickupResponse> Handle(MarkOrderReadyForPickupCommand request, CancellationToken cancellationToken)
    {
        var order = await _dbContext.CustomerOrders
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken)
            ?? throw new NotFoundException("Order", request.OrderId);

        // The pickup address comes from the order's own restaurant, never from the request.
        var restaurant = await _dbContext.Restaurants.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == order.RestaurantId, cancellationToken)
            ?? throw new NotFoundException("Restaurant", order.RestaurantId);

        var authorization = await _authorizationService.AuthorizeAsync(_currentUser.User, restaurant, new ResourceOwnerRequirement());
        if (!authorization.Succeeded)
        {
            _logger.LogWarning("User {UserId} tried to mark Order {OrderId} of a restaurant they don't own as ready.",
                _currentUser.UserId, order.Id);
            throw new ForbiddenException("You can only manage orders of your own restaurant.");
        }

        order.TransitionToReadyForPickup();

        var integrationEvent = OrderReadyForPickupIntegrationEvent.Create(
            order.Id, order.RestaurantId, order.RestaurantName, DateTime.UtcNow,
            restaurant.Address, restaurant.Latitude, restaurant.Longitude,
            order.CustomerAddress, order.CustomerLatitude, order.CustomerLongitude);

        // With the EF outbox, Publish only adds a row. SaveChanges writes it and the order in one transaction.
        await _publishEndpoint.Publish(integrationEvent, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderId} has been marked as Ready For Pickup.", order.Id);

        await _notificationService.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, order.Status,
            "Your order is ready. We are finding a courier.");

        return new MarkOrderReadyForPickupResponse(true);
    }
}
