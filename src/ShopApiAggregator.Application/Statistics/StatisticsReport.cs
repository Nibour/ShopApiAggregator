using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Statistics;

namespace ShopApiAggregator.Application.Statistics;

/// <summary>Reports how the external APIs perform.</summary>
/// <param name="store">Contains the statistics.</param>
/// <param name="connectors">One connector for each shop.</param>
/// <param name="rates">The source of the exchange rates.</param>
public sealed class StatisticsReport(
    IStatisticsStore store, IEnumerable<IShopConnector> connectors, IExchangeRateSource rates)
{
    /// <summary>Gets the statistics of every external API, including those that were never called.</summary>
    /// <param name="cancellationToken">Cancels loading.</param>
    /// <returns>The statistics: the shops in the order of the settings, then the exchange rates.</returns>
    public async Task<IReadOnlyList<ApiStatistics>> GetAsync(CancellationToken cancellationToken)
    {
        var recorded = (await store.GetAllAsync(cancellationToken)).ToDictionary(api => api.Name);

        return connectors
            .Select(connector => connector.Shop.Name)
            .Append(rates.Name)
            .Select(name => recorded.GetValueOrDefault(name) ?? new ApiStatistics(name))
            .ToList();
    }
}
