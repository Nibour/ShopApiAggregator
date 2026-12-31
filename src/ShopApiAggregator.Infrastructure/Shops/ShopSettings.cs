using System.ComponentModel.DataAnnotations;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>One shop in the settings.</summary>
/// <param name="Name">The name shown to users.</param>
/// <param name="Kind">The system the shop runs on.</param>
/// <param name="Address">The address of the shop's website.</param>
/// <param name="Currency">
/// The code of the currency of the prices. Only Shopify needs it, because its answers don't contain the currency.
/// </param>
public sealed record ShopSettings(
    [property: Required] string Name,
    ShopKind Kind,
    [property: Url] Uri Address,
    [property: StringLength(3, MinimumLength = 3)] string? Currency = null);
