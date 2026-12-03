using MediatR;
using OrderFlow.Domain.Enums;

namespace OrderFlow.Application.Features.Couriers.GetMyCourierProfile
{
    public record GetMyCourierProfileQuery : IRequest<CourierProfileDto>;

    public record CourierProfileDto(Guid CourierId, string Name, VehicleType VehicleType, bool IsAvailable);
}
