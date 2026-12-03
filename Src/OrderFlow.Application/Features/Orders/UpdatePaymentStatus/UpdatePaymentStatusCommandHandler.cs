using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Common.Exceptions;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Orders.UpdatePaymentStatus
{
    public class UpdatePaymentStatusCommandHandler : IRequestHandler<UpdatePaymentStatusCommand>
    {
        private readonly ILogger<UpdatePaymentStatusCommandHandler> _logger;
        private readonly IApplicationDbContext _dbContext;
        private readonly IOrderNotificationService _notificationService;

        public UpdatePaymentStatusCommandHandler(ILogger<UpdatePaymentStatusCommandHandler> logger, IApplicationDbContext dbContext,
            IOrderNotificationService notificationService)
        {
            _logger = logger;
            _dbContext = dbContext;
            _notificationService = notificationService;
        }

        public async Task Handle(UpdatePaymentStatusCommand request, CancellationToken cancellationToken)
        {
            var order = await _dbContext.CustomerOrders
               .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);

            if (order is null)
                throw new NotFoundException("Order", request.OrderId);

            if (IsAlreadyApplied(order.Payment, request.IsSucceeded))
            {
                _logger.LogInformation("Duplicate payment result for Order {OrderId} ignored. Payment is already {Payment}.",
                    order.Id, order.Payment);
                return;
            }

            if (request.IsSucceeded)
                order.MarkPaymentAsSucceeded();
            else
                order.MarkPaymentAsFailed();

            await _dbContext.SaveChangesAsync(cancellationToken);

            if (order.Payment == PaymentStatus.Succeeded)
            {
                _logger.LogInformation("Payment confirmed for Order {OrderId}. Status is ready for kitchen review.", order.Id);

                await _notificationService.NotifyRestaurantOfNewOrderAsync(
                    order.RestaurantId,
                    order.Id,
                    order.TotalAmount);

                await _notificationService.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, order.Status,
                    "Payment received. Waiting for the restaurant to accept your order.");
            }
            else if (order.Payment == PaymentStatus.RefundRequired)
            {
                _logger.LogWarning("Payment succeeded for cancelled Order {OrderId}. A refund is required.", order.Id);
            }
            else
            {
                _logger.LogWarning("Payment rejected for Order {OrderId}. The order was cancelled.", order.Id);

                await _notificationService.NotifyCustomerOfOrderStatusAsync(order.CustomerUserId, order.Id, order.Status,
                    "Your payment was declined, so the order was cancelled.");
            }
        }

        private static bool IsAlreadyApplied(PaymentStatus current, bool isSucceeded) =>
            isSucceeded
                ? current is PaymentStatus.Succeeded or PaymentStatus.RefundRequired
                : current is PaymentStatus.Failed;
    }
}
