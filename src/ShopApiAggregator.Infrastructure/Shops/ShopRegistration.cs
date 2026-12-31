using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Shops.Shopify;
using ShopApiAggregator.Infrastructure.Shops.WooCommerce;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>Registers the shops.</summary>
internal static class ShopRegistration
{
    /// <summary>The base address of the shops' Refit clients. It can't exist.</summary>
    /// <remarks>Refit asks for one, although every search brings the address of its shop.</remarks>
    private static readonly Uri NoAddress = new("https://shop.invalid/");

    /// <summary>Adds the shops from the settings, and a connector with its Refit client for each shop system.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The settings, from which the timeouts and the retry are read.</param>
    /// <returns>The same services.</returns>
    /// <remarks>
    /// Unknown settings stop the start, because .NET would otherwise silently leave out a shop it can't read. The
    /// connectors are transient, because a singleton would hold on to its HTTP client forever.
    /// </remarks>
    public static IServiceCollection AddShops(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSettings<ShopCatalogSettings>(binder => binder.ErrorOnUnknownConfiguration = true);
        services.AddSingleton<IShopRepository, ShopRepository>();
        services.AddSingleton<ProductReader>();

        services.AddRefitGeneratedClient<IShopifyApi>(
                new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.CamelCase)),
                nameof(ShopKind.Shopify))
            .ConfigureHttpClient(http => http.BaseAddress = NoAddress)
            .AddSourceHandlers(configuration);
        services.AddTransient<IShopConnector, ShopifyConnector>();

        services.AddRefitGeneratedClient<IWooCommerceApi>(
                new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.SnakeCase)),
                nameof(ShopKind.WooCommerce))
            .ConfigureHttpClient(http => http.BaseAddress = NoAddress)
            .AddSourceHandlers(configuration);
        services.AddTransient<IShopConnector, WooCommerceConnector>();

        return services;
    }
}
