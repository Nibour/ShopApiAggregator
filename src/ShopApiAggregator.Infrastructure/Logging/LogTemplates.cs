using Microsoft.Extensions.Logging;

namespace ShopApiAggregator.Infrastructure.Logging;

/// <summary>All log messages of the application, in one place.</summary>
public static partial class LogTemplates
{
    /// <summary>The message of <see cref="LogSourceFailed"/>.</summary>
    private const string SourceFailed = "{Source} failed and is paused for {PauseLength}";

    /// <summary>The message of <see cref="LogProductSkipped"/>.</summary>
    private const string ProductSkipped = "Product {Position} from {Shop} was skipped: {Reason}";

    /// <summary>The message of <see cref="LogAnomalyStarted"/>.</summary>
    private const string AnomalyStarted =
        "{Api} is unusually slow: its last {RecentRequests} requests took {RecentAverageMs:F0} ms on average, "
        + "compared to {OverallAverageMs:F0} ms since startup";

    /// <summary>The message of <see cref="LogAnomalyEnded"/>.</summary>
    private const string AnomalyEnded = "{Api} is no longer unusually slow ({RecentRequests} recent requests)";

    /// <summary>The message of <see cref="LogAnomalyCheckFailed"/>.</summary>
    private const string AnomalyCheckFailed = "Checking for unusually slow APIs failed";

    /// <summary>Logs that a source failed.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="source">The name of the source.</param>
    /// <param name="pauseLength">How long the source is left alone.</param>
    /// <param name="exception">What went wrong.</param>
    [LoggerMessage(LogLevel.Warning, SourceFailed)]
    public static partial void LogSourceFailed(
        this ILogger logger, string source, TimeSpan pauseLength, Exception exception);

    /// <summary>Logs that a product in a shop's answer couldn't be used.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="position">The position of the product in the answer, starting at one.</param>
    /// <param name="shop">The name of the shop.</param>
    /// <param name="reason">What is wrong with the product.</param>
    [LoggerMessage(LogLevel.Warning, ProductSkipped)]
    public static partial void LogProductSkipped(this ILogger logger, int position, string shop, string reason);

    /// <summary>Logs that an external API became unusually slow.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="api">The name of the external API.</param>
    /// <param name="recentRequests">The number of recent requests.</param>
    /// <param name="recentAverageMs">Their average response time in milliseconds.</param>
    /// <param name="overallAverageMs">The average response time since startup in milliseconds.</param>
    [LoggerMessage(LogLevel.Warning, AnomalyStarted)]
    public static partial void LogAnomalyStarted(
        this ILogger logger, string api, int recentRequests, double? recentAverageMs, double? overallAverageMs);

    /// <summary>Logs that an external API is no longer unusually slow.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="api">The name of the external API.</param>
    /// <param name="recentRequests">The number of recent requests, which may be too few to judge.</param>
    [LoggerMessage(LogLevel.Information, AnomalyEnded)]
    public static partial void LogAnomalyEnded(this ILogger logger, string api, int recentRequests);

    /// <summary>Logs that the check for slow external APIs failed.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">What went wrong.</param>
    [LoggerMessage(LogLevel.Error, AnomalyCheckFailed)]
    public static partial void LogAnomalyCheckFailed(this ILogger logger, Exception exception);
}
