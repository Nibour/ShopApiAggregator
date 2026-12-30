using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Offers;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Application;

/// <summary>Registers the application's use cases.</summary>
public static class ApplicationRegistration
{
    /// <summary>Adds the offer search, the currency catalog and their settings.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    /// <remarks>The interfaces in <see cref="Sources"/> must be registered separately.</remarks>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSettings<CacheLifetimes>();
        services.AddTransient<OfferSearch>();
        services.AddTransient<CurrencyCatalog>();

        return services;
    }
}
