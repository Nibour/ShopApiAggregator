using System.Text.Json;
using Microsoft.Extensions.Logging;
using ShopApiAggregator.Application.Logging;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>Turns a shop's products into offers.</summary>
/// <param name="logger">Logs the products that are skipped.</param>
internal sealed class ProductReader(ILogger<ProductReader> logger)
{
    /// <summary>Reads the products one by one, so that a broken one doesn't cost us the others.</summary>
    /// <typeparam name="TProduct">The type of the shop system's products.</typeparam>
    /// <param name="shop">The name of the shop.</param>
    /// <param name="products">The products as the shop sent them.</param>
    /// <param name="json">How the products are read.</param>
    /// <param name="convert">Turns a product into an offer.</param>
    /// <returns>The offers, in the shop's order.</returns>
    /// <exception cref="JsonException">There are products, but not one of them can be read.</exception>
    /// <remarks>
    /// If no product can be read, the shop has probably changed its format. An empty list would hide that, and would be
    /// kept in the cache as a valid answer. Products that <see cref="Offer"/> refuses because they have no price don't
    /// count, because those can be read.
    /// </remarks>
    public IReadOnlyList<Offer> ReadAll<TProduct>(
        string shop,
        IReadOnlyList<JsonElement> products,
        JsonSerializerOptions json,
        Func<TProduct, Offer> convert)
    {
        var offers = new List<Offer>(products.Count);
        var unreadable = 0;

        foreach (var (index, element) in products.Index())
        {
            try
            {
                var product = element.Deserialize<TProduct>(json) ?? throw new JsonException("The product is null.");
                offers.Add(convert(product));
            }
            catch (Exception exception)
                when (exception is JsonException or FormatException or OverflowException or ArgumentOutOfRangeException)
            {
                logger.LogProductSkipped(index + 1, shop, exception.Message);
                unreadable += exception is JsonException ? 1 : 0;
            }
        }

        if (unreadable > 0 && unreadable == products.Count)
        {
            throw new JsonException($"None of the {products.Count} products can be read.");
        }

        return offers;
    }
}
