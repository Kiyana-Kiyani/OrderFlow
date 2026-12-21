using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrderFlow.Infrastructure.Persistence.Seed
{
    public class DemoDataResetService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(30);

        private readonly IServiceProvider _services;
        private readonly ILogger<DemoDataResetService> _logger;

        public DemoDataResetService(IServiceProvider services, ILogger<DemoDataResetService> logger)
        {
            _services = services;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    var removedOrders = await DatabaseInitializer.ResetDemoDataAsync(_services, stoppingToken);
                    _logger.LogInformation("Demo data reset. Removed {Count} old demo orders.", removedOrders);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogWarning(ex, "Could not reset the demo data.");
                }
            }
        }
    }
}
