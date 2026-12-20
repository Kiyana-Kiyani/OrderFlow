using MediatR;
using Microsoft.Extensions.Logging;
using OrderFlow.Application.Abstractions.Authentication;
using OrderFlow.Application.Common.Models;

namespace OrderFlow.Application.Features.Auth.DemoLogin
{
    public class DemoLoginCommandHandler : IRequestHandler<DemoLoginCommand, AuthResult>
    {
        private readonly IAuthService _authService;
        private readonly ILogger<DemoLoginCommandHandler> _logger;

        public DemoLoginCommandHandler(IAuthService authService, ILogger<DemoLoginCommandHandler> logger)
        {
            _authService = authService;
            _logger = logger;
        }

        public async Task<AuthResult> Handle(DemoLoginCommand request, CancellationToken cancellationToken)
        {
            var result = await _authService.DemoLoginAsync(request.Role, cancellationToken);
            if (result.Succeeded)
                _logger.LogInformation("Demo session started as {Role}.", request.Role);
            return result;
        }
    }
}
