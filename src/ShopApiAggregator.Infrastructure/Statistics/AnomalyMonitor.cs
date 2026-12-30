using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Logging;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Logs when an external API becomes unusually slow, and when that is over.</summary>
/// <param name="store">Contains the response times.</param>
/// <param name="settings">Define what is unusually slow.</param>
/// <param name="logger">Logs the changes.</param>
/// <remarks>Only one check may run at a time.</remarks>
internal sealed class AnomalyMonitor(
    IStatisticsStore store, IOptions<AnomalySettings> settings, ILogger<AnomalyMonitor> logger)
{
    /// <summary>Decides what is unusually slow.</summary>
    private readonly AnomalyRule rule = new(settings.Value.PercentAbove, settings.Value.MinimumRequests);

    /// <summary>The external APIs that were unusually slow in the last check.</summary>
    private readonly HashSet<string> slowApis = [];

    /// <summary>Checks every external API.</summary>
    /// <remarks>Only changes are logged, so a slow hour doesn't fill the log with the same warning.</remarks>
    public void Check()
    {
        foreach (var api in store.Read())
        {
            Check(api.Name, store.ReadWindow(api.Name));
        }
    }

    /// <summary>Checks one external API.</summary>
    /// <param name="api">The name of the external API.</param>
    /// <param name="window">Its response times.</param>
    private void Check(string api, PerformanceWindow window)
    {
        if (!rule.IsAnomaly(window))
        {
            if (slowApis.Remove(api))
            {
                logger.LogAnomalyEnded(api, window.RecentRequests);
            }
        }
        else if (slowApis.Add(api))
        {
            logger.LogAnomalyStarted(api, window.RecentRequests, window.RecentAverageMs, window.OverallAverageMs);
        }
    }
}
