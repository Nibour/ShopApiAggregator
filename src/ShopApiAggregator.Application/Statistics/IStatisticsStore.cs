using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Statistics;

/// <summary>Loads and saves the statistics of the external APIs.</summary>
/// <remarks>The calculations are in <see cref="ApiStatistics"/>, so another storage doesn't repeat them.</remarks>
public interface IStatisticsStore
{
    /// <summary>Loads the statistics of every external API that was called.</summary>
    /// <param name="cancellationToken">Cancels loading.</param>
    /// <returns>The statistics, in no particular order.</returns>
    Task<IReadOnlyList<ApiStatistics>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Changes the statistics of one external API.</summary>
    /// <param name="api">The name of the external API.</param>
    /// <param name="change">Creates the new statistics from the saved ones, or from empty ones the first time.</param>
    /// <param name="cancellationToken">Cancels the change.</param>
    /// <returns>A task that ends once the new statistics are saved.</returns>
    /// <remarks>
    /// Two changes at the same moment must both count. A store may repeat <paramref name="change"/> to achieve this.
    /// </remarks>
    Task UpdateAsync(string api, Func<ApiStatistics, ApiStatistics> change, CancellationToken cancellationToken);
}
