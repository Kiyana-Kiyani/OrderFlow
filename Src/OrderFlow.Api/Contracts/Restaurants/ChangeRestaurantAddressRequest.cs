namespace OrderFlow.Api.Contracts.Restaurants
{
    public record ChangeRestaurantAddressRequest(
        string NewAddress,
        double NewLatitude,
        double NewLongitude
    );
}
