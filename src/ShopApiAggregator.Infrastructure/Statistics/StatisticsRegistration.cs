using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Statistics;

/// <summary>Registers the statistics about the external APIs.</summary>
internal static class StatisticsRegistration
{
    /// <summary>Adds the statistics store and its settings.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    /// <remarks>
    /// The store also needs the settings of the anomaly check, to know how long to keep single requests.
    /// </remarks>
    public static IServiceCollection AddRequestStatistics(this IServiceCollection services)
    {
        services.AddStatisticsSettings();
        services.AddSettings<AnomalySettings>();
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IStatisticsStore>(CreateStore);

        return services;
    }

    /// <summary>Adds the background check for external APIs that become unusually slow.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    /// <remarks>It needs the statistics store, which is added separately.</remarks>
    public static IServiceCollection AddAnomalyCheck(this IServiceCollection services)
    {
        services.AddSingleton<AnomalyMonitor>();
        services.AddHostedService<AnomalyService>();

        return services;
    }

    /// <summary>Adds the limits between fast, average and slow.</summary>
    /// <param name="services">The services to add to.</param>
    private static void AddStatisticsSettings(this IServiceCollection services)
    {
        var fastBelow = $"{StatisticsSettings.SectionName}:{nameof(StatisticsSettings.FastBelowMs)}";
        var slowAbove = $"{StatisticsSettings.SectionName}:{nameof(StatisticsSettings.SlowAboveMs)}";

        services.AddSettings<StatisticsSettings>()
            .Validate(
                statistics => statistics.FastBelowMs <= statistics.SlowAboveMs,
                $"{fastBelow} must not be above {slowAbove}.");
    }

    /// <summary>Creates a store that knows every source with an HTTP client.</summary>
    /// <param name="provider">Provides the sources, the settings and the clock.</param>
    /// <returns>The store.</returns>
    private static InMemoryStatisticsStore CreateStore(IServiceProvider provider)
    {
        var limits = provider.GetRequiredService<IOptions<StatisticsSettings>>().Value;
        var anomalies = provider.GetRequiredService<IOptions<AnomalySettings>>().Value;

        return new InMemoryStatisticsStore(
            provider.GetServices<SourceName>().Select(source => source.Value),
            new BucketLimits(limits.FastBelowMs, limits.SlowAboveMs),
            anomalies.Window,
            provider.GetRequiredService<TimeProvider>());
    }
}
