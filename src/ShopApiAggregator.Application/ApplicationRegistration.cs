using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShopApiAggregator.Application.Auth;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Offers;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Application;

/// <summary>Registers the application's use cases.</summary>
public static class ApplicationRegistration
{
    /// <summary>Adds the offer search, the currency catalog, the statistics, the login and their settings.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    /// <remarks>
    /// The interfaces in <see cref="Sources"/> and <see cref="Auth"/>, and the <see cref="IStatisticsStore"/>, must be
    /// registered separately.
    /// </remarks>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSettings<CacheLifetimes>();
        services.AddTransient<OfferSearch>();
        services.AddTransient<CurrencyCatalog>();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSettings<StatisticsSettings>();
        services.AddSettings<AnomalySettings>();
        services.AddTransient<StatisticsRecorder>();
        services.AddTransient<StatisticsReport>();
        services.AddSingleton<AnomalyMonitor>();

        services.AddSettings<AuthSettings>();
        services.AddTransient<LoginService>();

        return services;
    }
}
