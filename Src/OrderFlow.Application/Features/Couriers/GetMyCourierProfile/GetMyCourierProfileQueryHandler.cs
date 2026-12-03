using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderFlow.Application.Abstractions;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Exceptions;

namespace OrderFlow.Application.Features.Couriers.GetMyCourierProfile
{
    public class GetMyCourierProfileQueryHandler : IRequestHandler<GetMyCourierProfileQuery, CourierProfileDto>
    {
        private readonly IApplicationDbContext _dbContext;
        private readonly ICurrentUser _currentUser;

        public GetMyCourierProfileQueryHandler(IApplicationDbContext dbContext, ICurrentUser currentUser)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
        }

        public async Task<CourierProfileDto> Handle(GetMyCourierProfileQuery request, CancellationToken cancellationToken)
        {
            return await _dbContext.Couriers.AsNoTracking()
                .Where(c => c.Id == _currentUser.UserId)
                .Select(c => new CourierProfileDto(c.Id, c.Name, c.VehicleType, c.IsAvailable))
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Courier Profile", _currentUser.UserId);
        }
    }
}
