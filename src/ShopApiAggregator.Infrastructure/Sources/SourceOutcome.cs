namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>How the data of a source was obtained.</summary>
internal enum SourceOutcome
{
    /// <summary>The source was called and answered.</summary>
    Fetched,

    /// <summary>The data was already there, or another caller was already fetching it.</summary>
    Cached,

    /// <summary>There is no data, because the source failed, is paused or may not be called more often.</summary>
    Unavailable
}
