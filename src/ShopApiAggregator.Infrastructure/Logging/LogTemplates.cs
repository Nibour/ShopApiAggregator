using Microsoft.Extensions.Logging;

namespace ShopApiAggregator.Infrastructure.Logging;

/// <summary>All log messages of the application, in one place.</summary>
public static partial class LogTemplates
{
    /// <summary>The message of <see cref="LogSourceFailed"/>.</summary>
    private const string SourceFailed = "{Source} failed and is paused for {PauseLength}";

    /// <summary>The message of <see cref="LogProductSkipped"/>.</summary>
    private const string ProductSkipped = "Product {Position} from {Shop} was skipped: {Reason}";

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
}
