namespace OrderFlow.Application.Features.Couriers.GetAvailableJobs
{
    public record AvailableJobDto(
        Guid OrderId,
        Guid RestaurantId,
        string RestaurantName,
        string RestaurantAddress,
        double RestaurantLatitude,
        double RestaurantLongitude,
        string CustomerAddress,
        double CustomerLatitude,
        double CustomerLongitude,
        decimal TotalAmount,
        DateTime CreatedAtUtc);
}
