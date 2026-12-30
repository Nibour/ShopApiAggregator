using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application;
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
    public static IServiceCollection AddRequestStatistics(this IServiceCollection services)
    {
        services.AddStatisticsSettings();
        services.AddAnomalySettings();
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
        const string FastBelow = $"{StatisticsSettings.SectionName}:{nameof(StatisticsSettings.FastBelowMs)}";
        const string SlowAbove = $"{StatisticsSettings.SectionName}:{nameof(StatisticsSettings.SlowAboveMs)}";

        services.AddOptions<StatisticsSettings>()
            .BindConfiguration(StatisticsSettings.SectionName)
            .ValidatePositive(FastBelow, statistics => statistics.FastBelowMs)
            .Validate(
                statistics => statistics.FastBelowMs <= statistics.SlowAboveMs,
                $"{FastBelow} must not be above {SlowAbove}.")
            .ValidateOnStart();
    }

    /// <summary>Adds the settings of the anomaly check.</summary>
    /// <param name="services">The services to add to.</param>
    /// <remarks>The store needs them too, to know how long to keep single requests.</remarks>
    private static void AddAnomalySettings(this IServiceCollection services)
    {
        const string Section = AnomalySettings.SectionName;

        services.AddOptions<AnomalySettings>()
            .BindConfiguration(Section)
            .ValidatePositive($"{Section}:{nameof(AnomalySettings.Interval)}", anomalies => anomalies.Interval)
            .ValidatePositive($"{Section}:{nameof(AnomalySettings.Window)}", anomalies => anomalies.Window)
            .ValidatePositive($"{Section}:{nameof(AnomalySettings.PercentAbove)}", anomalies => anomalies.PercentAbove)
            .ValidatePositive(
                $"{Section}:{nameof(AnomalySettings.MinimumRequests)}", anomalies => anomalies.MinimumRequests)
            .ValidateOnStart();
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
