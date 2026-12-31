using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Logging;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Runs the anomaly check regularly while the application runs.</summary>
/// <param name="monitor">Does the check.</param>
/// <param name="settings">Contains the time between two checks.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">Logs checks that fail.</param>
internal sealed class AnomalyService(
    AnomalyMonitor monitor,
    IOptions<AnomalySettings> settings,
    TimeProvider time,
    ILogger<AnomalyService> logger) : BackgroundService
{
    /// <inheritdoc/>
    /// <remarks>
    /// A check that fails is only logged, because an error that leaves a background service stops the whole
    /// application.
    /// </remarks>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(settings.Value.Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await monitor.CheckAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogAnomalyCheckFailed(exception);
            }
        }
    }
}
