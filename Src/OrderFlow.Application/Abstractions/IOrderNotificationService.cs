using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Abstractions
{
    public interface IOrderNotificationService
    {
        Task NotifyRestaurantOfNewOrderAsync(Guid restaurantId, Guid orderId, decimal totalAmount);
        Task NotifyRestaurantOfOrderStatusAsync(Guid restaurantId, Guid orderId, OrderStatus status);
        Task NotifyCustomerOfOrderStatusAsync(Guid customerId, Guid orderId, OrderStatus status, string message);
    }
}
