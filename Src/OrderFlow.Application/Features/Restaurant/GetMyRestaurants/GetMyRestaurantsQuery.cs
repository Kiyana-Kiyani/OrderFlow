using MediatR;
using OrderFlow.Application.Features.Restaurant.GetRestaurants;

namespace OrderFlow.Application.Features.Restaurant.GetMyRestaurants
{
    public record GetMyRestaurantsQuery : IRequest<IReadOnlyList<GetRestaurantsResponse>>;
}
