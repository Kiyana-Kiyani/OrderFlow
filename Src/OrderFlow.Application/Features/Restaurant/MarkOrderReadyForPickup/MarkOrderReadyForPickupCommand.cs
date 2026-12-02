using MediatR;

namespace OrderFlow.Application.Features.Restaurant.MarkOrderReadyForPickup;

// The restaurant is not part of the request: it is always read from the order itself.
public record MarkOrderReadyForPickupCommand(Guid OrderId) : IRequest<MarkOrderReadyForPickupResponse>;
