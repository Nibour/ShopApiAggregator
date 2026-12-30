using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Offers;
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
        services.AddCacheLifetimes();
        services.AddTransient<OfferSearch>();
        services.AddTransient<CurrencyCatalog>();

        return services;
    }

    /// <summary>Adds the cache lifetimes from the settings.</summary>
    /// <param name="services">The services to add to.</param>
    /// <remarks>They are checked at startup, so that a wrong value is noticed before the first search.</remarks>
    private static void AddCacheLifetimes(this IServiceCollection services)
    {
        const string Section = CacheLifetimes.SectionName;

        services.AddOptions<CacheLifetimes>()
            .BindConfiguration(Section)
            .ValidatePositive($"{Section}:{nameof(CacheLifetimes.ShopResults)}", cache => cache.ShopResults)
            .ValidatePositive($"{Section}:{nameof(CacheLifetimes.ExchangeRates)}", cache => cache.ExchangeRates)
            .ValidatePositive($"{Section}:{nameof(CacheLifetimes.Currencies)}", cache => cache.Currencies)
            .ValidateOnStart();
    }
}
