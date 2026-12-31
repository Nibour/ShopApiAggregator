using Microsoft.Extensions.Logging;

namespace ShopApiAggregator.Application.Logging;

#pragma warning disable CS1591 // The names and the messages explain themselves.

public static partial class LogTemplates
{
    private const string SourceFailed = "{Source} failed and is paused for {PauseLength}";
    private const string ProductSkipped = "Product {Position} from {Shop} was skipped: {Reason}";
    private const string AnomalyStarted =
        "{Api} is unusually slow: its last {RecentRequests} requests took {RecentAverageMs:F0} ms on average, "
        + "compared to {OverallAverageMs:F0} ms since startup";
    private const string AnomalyEnded = "{Api} is no longer unusually slow ({RecentRequests} recent requests)";
    private const string AnomalyCheckFailed = "Checking for unusually slow APIs failed";

    [LoggerMessage(LogLevel.Warning, SourceFailed)]
    public static partial void LogSourceFailed(
        this ILogger logger, string source, TimeSpan pauseLength, Exception exception);

    [LoggerMessage(LogLevel.Warning, ProductSkipped)]
    public static partial void LogProductSkipped(this ILogger logger, int position, string shop, string reason);

    [LoggerMessage(LogLevel.Warning, AnomalyStarted)]
    public static partial void LogAnomalyStarted(
        this ILogger logger, string api, int recentRequests, double? recentAverageMs, double? overallAverageMs);

    [LoggerMessage(LogLevel.Information, AnomalyEnded)]
    public static partial void LogAnomalyEnded(this ILogger logger, string api, int recentRequests);

    [LoggerMessage(LogLevel.Error, AnomalyCheckFailed)]
    public static partial void LogAnomalyCheckFailed(this ILogger logger, Exception exception);
}
