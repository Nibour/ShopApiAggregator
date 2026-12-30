using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Infrastructure.Logging;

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
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(settings.Value.Interval, time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            CheckSafely();
        }
    }

    /// <summary>Runs one check, and logs an error instead of passing it on.</summary>
    /// <remarks>An error that leaves a background service stops the whole application.</remarks>
    private void CheckSafely()
    {
        try
        {
            monitor.Check();
        }
        catch (Exception exception)
        {
            logger.LogAnomalyCheckFailed(exception);
        }
    }
}
