using MediatR;

namespace OrderFlow.Application.Features.Restaurant.RejectOrder
{
    public record RejectOrderCommand(Guid OrderId, string? Reason) : IRequest;

    // Request body. The order id comes from the route.
    public record RejectOrderRequest(string? Reason);
}
