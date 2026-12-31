using System.Collections.Concurrent;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Keeps the statistics in memory until the application stops.</summary>
internal sealed class InMemoryStatisticsStore : IStatisticsStore
{
    /// <summary>The statistics, by the name of the external API.</summary>
    private readonly ConcurrentDictionary<string, ApiStatistics> statistics = new();

    /// <inheritdoc/>
    public Task<IReadOnlyList<ApiStatistics>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApiStatistics>>(statistics.Values.ToList());

    /// <inheritdoc/>
    public Task UpdateAsync(string api, Func<ApiStatistics, ApiStatistics> change, CancellationToken cancellationToken)
    {
        statistics.AddOrUpdate(api, _ => change(new ApiStatistics(api)), (_, saved) => change(saved));

        return Task.CompletedTask;
    }
}
