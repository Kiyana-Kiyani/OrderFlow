using MediatR;

namespace OrderFlow.Application.Features.Auth.GetCurrentUser
{
    public record GetCurrentUserQuery : IRequest<CurrentUserResponse>;
    public record CurrentUserResponse(Guid UserId, string? Email, IReadOnlyList<string> Roles, bool IsDemo);
}
