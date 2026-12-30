namespace ShopApiAggregator.Application.Sources;

/// <summary>The single way to get data from an external API.</summary>
/// <remarks>
/// It reuses recent answers and leaves a failing API alone for a while,
/// so that no caller has to deal with either.
/// </remarks>
public interface ISourceGateway
{
    /// <summary>Gets data from the cache or, if it isn't there, from the external API.</summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <param name="source">The name of the external API.</param>
    /// <param name="key">Identifies the data among everything this API provides.</param>
    /// <param name="lifetime">How long the data may be reused.</param>
    /// <param name="fetch">Gets the data from the external API.</param>
    /// <param name="cancellationToken">Cancels waiting for the data.</param>
    /// <returns>The data, or <see langword="null"/> if it is unavailable.</returns>
    Task<T?> GetAsync<T>(
        string source,
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T>> fetch,
        CancellationToken cancellationToken)
        where T : class;
}
