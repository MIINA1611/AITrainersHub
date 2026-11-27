using AITrainersHub.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AITrainersHub.Infrastructure.Services.JobSync
{
    /// <summary>
    /// Runs the job-board synchronization on a configurable interval. The
    /// service is registered by <c>AddHostedService</c>, waits for application
    /// startup and resolves the scoped sync service from a new scope on every
    /// run so DbContext and MediatR lifetimes are respected.
    /// </summary>
    public sealed class JobSyncBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly JobSyncOptions _options;
        private readonly ILogger<JobSyncBackgroundService> _logger;

        public JobSyncBackgroundService(
            IServiceScopeFactory scopeFactory,
            IOptions<JobSyncOptions> options,
            ILogger<JobSyncBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled)
            {
                _logger.LogInformation(
                    "Job synchronization background service is disabled by configuration.");
                return;
            }

            var startupDelay = TimeSpan.FromSeconds(Math.Max(0, _options.StartupDelaySeconds));

            if (startupDelay > TimeSpan.Zero)
            {
                _logger.LogInformation(
                    "Job synchronization will start in {StartupDelaySeconds} seconds.",
                    startupDelay.TotalSeconds);

                try
                {
                    await Task.Delay(startupDelay, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
            }

            var interval = TimeSpan.FromHours(Math.Max(1, _options.SyncIntervalHours));

            using var timer = new PeriodicTimer(interval);

            do
            {
                await RunSynchronizationAsync(stoppingToken);
            }
            while (await WaitForNextTickAsync(timer, stoppingToken));
        }

        private async Task RunSynchronizationAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var synchronizationService = scope.ServiceProvider
                    .GetRequiredService<IPlatformJobSyncService>();

                await synchronizationService.SyncAllConfiguredPlatformsAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Normal shutdown.
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "An unhandled error occurred during the scheduled job synchronization run.");
            }
        }

        private static async Task<bool> WaitForNextTickAsync(
            PeriodicTimer timer,
            CancellationToken cancellationToken)
        {
            try
            {
                return await timer.WaitForNextTickAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return false;
            }
        }
    }
}
