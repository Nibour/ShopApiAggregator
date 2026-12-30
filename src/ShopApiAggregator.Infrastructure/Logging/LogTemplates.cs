using Microsoft.Extensions.Logging;

namespace ShopApiAggregator.Infrastructure.Logging;

/// <summary>All log messages of the application, in one place.</summary>
public static partial class LogTemplates
{
    /// <summary>The message of <see cref="LogSourceFailed"/>.</summary>
    private const string SourceFailed = "{Source} failed and is paused for {PauseLength}";

    /// <summary>Logs that a source failed.</summary>
    /// <param name="logger">The logger.</param>
    /// <param name="source">The name of the source.</param>
    /// <param name="pauseLength">How long the source is left alone.</param>
    /// <param name="exception">What went wrong.</param>
    [LoggerMessage(LogLevel.Warning, SourceFailed)]
    public static partial void LogSourceFailed(
        this ILogger logger, string source, TimeSpan pauseLength, Exception exception);
}
