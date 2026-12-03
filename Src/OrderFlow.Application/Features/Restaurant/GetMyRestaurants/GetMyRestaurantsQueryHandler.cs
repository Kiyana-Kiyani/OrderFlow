using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Features.Restaurant.GetRestaurants;

namespace OrderFlow.Application.Features.Restaurant.GetMyRestaurants
{
    public class GetMyRestaurantsQueryHandler : IRequestHandler<GetMyRestaurantsQuery, IReadOnlyList<GetRestaurantsResponse>>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;

        public GetMyRestaurantsQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
        }
        public async Task<IReadOnlyList<GetRestaurantsResponse>> Handle(GetMyRestaurantsQuery request, CancellationToken cancellationToken)
        {
            return await _dbContext.Restaurants.AsNoTracking()
                .Where(r => r.OwnerUserId == _currentUser.UserId)
                .OrderBy(r => r.Name)
                .Select(r => new GetRestaurantsResponse(r.Id, r.Name, r.Address, r.Description, r.IsActive))
                .ToListAsync(cancellationToken);
        }
    }
}
