using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Logging;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Statistics;

/// <summary>Logs when an external API becomes unusually slow, and when that is over.</summary>
/// <param name="store">Contains the response times.</param>
/// <param name="settings">Define what is unusually slow.</param>
/// <param name="time">The clock.</param>
/// <param name="logger">Logs the changes.</param>
/// <remarks>Only one check may run at a time.</remarks>
public sealed class AnomalyMonitor(
    IStatisticsStore store, IOptions<AnomalySettings> settings, TimeProvider time, ILogger<AnomalyMonitor> logger)
{
    /// <summary>Decides what is unusually slow.</summary>
    private readonly AnomalyRule rule = new(settings.Value.PercentAbove, settings.Value.MinimumRequests);

    /// <summary>The external APIs that were unusually slow in the last check.</summary>
    private readonly HashSet<string> slowApis = [];

    /// <summary>Checks every external API.</summary>
    /// <param name="cancellationToken">Cancels the check.</param>
    /// <returns>A task that ends with the check.</returns>
    /// <remarks>Only changes are logged, so a slow hour doesn't fill the log with the same warning.</remarks>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        foreach (var api in await store.GetAllAsync(cancellationToken))
        {
            var window = api.GetWindow(since: time.GetUtcNow() - settings.Value.Window);

            if (rule.IsAnomaly(window))
            {
                if (slowApis.Add(api.Name))
                {
                    logger.LogAnomalyStarted(
                        api.Name, window.RecentRequests, window.RecentAverageMs, window.OverallAverageMs);
                }
            }
            else if (slowApis.Remove(api.Name))
            {
                logger.LogAnomalyEnded(api.Name, window.RecentRequests);
            }
        }
    }
}
