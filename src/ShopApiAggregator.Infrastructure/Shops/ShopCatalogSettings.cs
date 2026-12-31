using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>The shops that are searched.</summary>
public sealed record ShopCatalogSettings : ISettings
{
    /// <inheritdoc/>
    public static string SectionName => "ShopCatalog";

    /// <summary>Gets the shops, in the order they are shown.</summary>
    [MinLength(1)]
    [ValidateEnumeratedItems]
    public IReadOnlyList<ShopSettings> Shops { get; init; } = [];
}
