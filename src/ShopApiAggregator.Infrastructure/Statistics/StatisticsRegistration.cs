using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Registers where the statistics are kept and when they are checked.</summary>
internal static class StatisticsRegistration
{
    /// <summary>Adds the statistics store and the background check for unusually slow APIs.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddRequestStatistics(this IServiceCollection services)
    {
        services.AddSingleton<IStatisticsStore, InMemoryStatisticsStore>();
        services.AddHostedService<AnomalyService>();

        return services;
    }
}
