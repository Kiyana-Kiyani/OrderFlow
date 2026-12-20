using MediatR;
using OrderFlow.Application.Abstractions.Authentication;

using OrderFlow.Application.Common.Demo;

namespace OrderFlow.Application.Features.Auth.GetCurrentUser
{
    public class GetCurrentUserQueryHandler : IRequestHandler<GetCurrentUserQuery, CurrentUserResponse>
    {
        private readonly ICurrentUser _currentUser;

        public GetCurrentUserQueryHandler(ICurrentUser currentUser)
        {
            _currentUser = currentUser;
        }
        public Task<CurrentUserResponse> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken) =>
            Task.FromResult(new CurrentUserResponse(_currentUser.UserId, _currentUser.Email, _currentUser.Roles,
                DemoAccounts.IsDemo(_currentUser.Email)));
    }
}
