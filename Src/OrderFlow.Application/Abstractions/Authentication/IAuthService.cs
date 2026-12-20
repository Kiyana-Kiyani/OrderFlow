using OrderFlow.Application.Common.Models;

namespace OrderFlow.Application.Abstractions.Authentication
{
    public interface IAuthService
    {
        Task<AuthResult> RegisterAsync(string email, string password, CancellationToken cancellationToken);
        Task<AuthResult> LoginAsync(string email, string password, CancellationToken cancellationToken);
        Task<AuthResult> RefreshTokenAsync(string expiredToken, string refreshToken, CancellationToken cancellationToken);
        Task<AuthResult> LogoutAsync(Guid userId, CancellationToken cancellationToken);
        Task<AuthResult> DemoLoginAsync(string role, CancellationToken cancellationToken);
    }
}
