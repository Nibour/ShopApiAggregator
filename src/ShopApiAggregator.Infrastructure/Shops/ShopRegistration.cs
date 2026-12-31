using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Currencies.Frankfurter;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Shops.Shopify;
using ShopApiAggregator.Infrastructure.Shops.WooCommerce;
using UrlAttribute = System.ComponentModel.DataAnnotations.UrlAttribute;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>Registers the shops from the settings.</summary>
internal static class ShopRegistration
{
    /// <summary>The number of letters in a currency code.</summary>
    private const int CurrencyCodeLength = 3;

    /// <summary>The base address of the shops' Refit clients. It can't exist.</summary>
    /// <remarks>Refit asks for one, although every search brings the address of its shop.</remarks>
    private static readonly Uri NoAddress = new("https://shop.invalid/");

    /// <summary>Adds a Refit client for each shop system and a connector for every shop in the settings.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The settings.</param>
    /// <returns>The same services.</returns>
    /// <exception cref="InvalidOperationException">There are no shops, or the settings of one are wrong.</exception>
    /// <remarks>The connectors are transient, because a singleton would hold on to its HTTP client forever.</remarks>
    public static IServiceCollection AddShops(this IServiceCollection services, IConfiguration configuration)
    {
        var shops = configuration.GetSection(ShopSettings.SectionName).GetChildren().ToList();

        if (shops.Count == 0)
        {
            throw new InvalidOperationException($"{ShopSettings.SectionName}: at least one shop is needed.");
        }

        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { FrankfurterSource.ApiName };
        services.AddSingleton<ProductReader>();
        services.AddRefitGeneratedClient<IShopifyApi>(
                new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.CamelCase)),
                nameof(ShopKind.Shopify))
            .ConfigureHttpClient(http => http.BaseAddress = NoAddress)
            .AddSourceHandlers(configuration);
        services.AddRefitGeneratedClient<IWooCommerceApi>(
                new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.SnakeCase)),
                nameof(ShopKind.WooCommerce))
            .ConfigureHttpClient(http => http.BaseAddress = NoAddress)
            .AddSourceHandlers(configuration);

        foreach (var shop in shops)
        {
            services.AddShop(Read(shop), shop.Path, usedNames);
        }

        return services;
    }

    /// <summary>Reads the settings of one shop.</summary>
    /// <param name="section">The section of the shop.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidOperationException">A value can't be read, such as an unknown shop system.</exception>
    /// <remarks>Reading the whole list at once would silently leave out a shop with such a value.</remarks>
    private static ShopSettings Read(IConfigurationSection section) =>
        section.Get<ShopSettings>() ?? new ShopSettings();

    /// <summary>Checks the settings of one shop and adds it.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="settings">The settings of the shop.</param>
    /// <param name="section">Where the settings are, for error messages.</param>
    /// <param name="usedNames">The names that are already taken. The shop's name is added to them.</param>
    private static void AddShop(
        this IServiceCollection services, ShopSettings settings, string section, HashSet<string> usedNames)
    {
        var name = string.IsNullOrWhiteSpace(settings.Name)
            ? throw Invalid(section, nameof(ShopSettings.Name), "is missing")
            : settings.Name;
        var place = $"{section} ({name})";

        if (!usedNames.Add(name))
        {
            throw Invalid(place, nameof(ShopSettings.Name), "is already used by another source");
        }

        var kind = settings.Kind ?? throw Invalid(place, nameof(ShopSettings.Kind), "is missing");
        var address = settings.Address is { } given && new UrlAttribute().IsValid(given)
            ? given
            : throw Invalid(place, nameof(ShopSettings.Address), "must be a complete web address");
        var create = CreateConnector(kind, new Shop(name, address), settings.Currency, place);

        services.AddTransient(create);
    }

    /// <summary>Prepares the connector for a shop.</summary>
    /// <param name="kind">The shop system.</param>
    /// <param name="shop">The shop.</param>
    /// <param name="currency">The currency from the settings.</param>
    /// <param name="place">Where the settings are, for error messages.</param>
    /// <returns>Creates the connector.</returns>
    private static Func<IServiceProvider, IShopConnector> CreateConnector(
        ShopKind kind, Shop shop, string? currency, string place)
    {
        switch (kind)
        {
            case ShopKind.Shopify:
                var code = currency is { Length: CurrencyCodeLength }
                    ? currency
                    : throw Invalid(place, nameof(ShopSettings.Currency), "must be a three-letter code");

                return provider => new ShopifyConnector(
                    shop,
                    code,
                    provider.GetRequiredService<IShopifyApi>(),
                    provider.GetRequiredService<ProductReader>());
            case ShopKind.WooCommerce:
                return provider => new WooCommerceConnector(
                    shop,
                    provider.GetRequiredService<IWooCommerceApi>(),
                    provider.GetRequiredService<ProductReader>());
            default:
                throw new UnreachableException();
        }
    }

    /// <summary>Describes a wrong setting.</summary>
    /// <param name="place">Where the shop's settings are.</param>
    /// <param name="setting">The name of the setting.</param>
    /// <param name="problem">What is wrong with it.</param>
    /// <returns>The exception to throw.</returns>
    private static InvalidOperationException Invalid(string place, string setting, string problem) =>
        new($"{place}: {setting} {problem}.");
}
