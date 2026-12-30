using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Logging;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>Turns a shop's products into offers.</summary>
/// <param name="logger">Logs the products that are skipped.</param>
internal sealed class ProductReader(ILogger<ProductReader> logger)
{
    /// <summary>Reads the products one by one, so that a broken one doesn't cost us the others.</summary>
    /// <typeparam name="TProduct">The type of the shop system's products.</typeparam>
    /// <param name="shop">The name of the shop.</param>
    /// <param name="products">The products as the shop sent them.</param>
    /// <param name="type">Describes how to read a product.</param>
    /// <param name="convert">Turns a product into an offer.</param>
    /// <returns>The offers, in the shop's order.</returns>
    /// <exception cref="JsonException">There are products, but not one of them can be read.</exception>
    /// <remarks>
    /// If no product can be read, the shop has probably changed its format. An empty list would hide that, and would be
    /// kept in the cache as a valid answer. Products without a price don't count, because those can be read.
    /// </remarks>
    public IReadOnlyList<Offer> ReadAll<TProduct>(
        string shop,
        IReadOnlyList<JsonElement> products,
        JsonTypeInfo<TProduct> type,
        Func<TProduct, Offer> convert)
    {
        var offers = new List<Offer>(products.Count);
        var unreadable = 0;

        for (var index = 0; index < products.Count; index++)
        {
            try
            {
                offers.Add(Read(products[index], type, convert));
            }
            catch (Exception exception) when (exception is JsonException or FormatException or OverflowException)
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

    /// <summary>Reads one product.</summary>
    /// <typeparam name="TProduct">The type of the shop system's products.</typeparam>
    /// <param name="json">The product as the shop sent it.</param>
    /// <param name="type">Describes how to read a product.</param>
    /// <param name="convert">Turns a product into an offer.</param>
    /// <returns>The offer.</returns>
    /// <exception cref="FormatException">The product has no real price.</exception>
    /// <remarks>
    /// Shops use a price of zero for "call for price". Listed as an offer, it would wrongly be the cheapest one.
    /// </remarks>
    private static Offer Read<TProduct>(JsonElement json, JsonTypeInfo<TProduct> type, Func<TProduct, Offer> convert)
    {
        var product = json.Deserialize(type) ?? throw new JsonException("The product is null.");
        var offer = convert(product);

        return offer.Price > 0 ? offer : throw new FormatException($"'{offer.Name}' has no price.");
    }
}
