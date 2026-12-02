using MediatR;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace OrderFlow.Application.Behaviors
{
    public class PerformanceBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : IRequest
    {
        private readonly Stopwatch _timer;
        private readonly ILogger<TRequest> _logger;

        public PerformanceBehavior(ILogger<TRequest> logger)
        {
            _logger = logger;
            _timer = new Stopwatch();
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            _timer.Start();

            var response = await next();

            var elapsedMilliseconds = _timer.ElapsedMilliseconds;

            if (elapsedMilliseconds > 500)
            {
                var requestName = typeof(TRequest).Name;

                // Log only the request type, never the request body: commands like Login and RefreshToken
                // carry passwords and tokens that must not end up in logs.
                _logger.LogWarning(
                    "OrderFlow Long Running Request: {Name} ({ElapsedMilliseconds} milliseconds)",
                    requestName, elapsedMilliseconds);
            }
            return response;
        }
    }
}