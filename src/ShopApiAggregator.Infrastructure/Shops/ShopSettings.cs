namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>One shop in the settings.</summary>
/// <remarks>Everything is optional here, so that a missing value can be reported together with the shop's name.</remarks>
public sealed record ShopSettings
{
    /// <summary>The section the list of shops is read from.</summary>
    public const string SectionName = "Shops";

    /// <summary>Gets the name shown to users.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the shop system.</summary>
    public ShopKind? Kind { get; init; }

    /// <summary>Gets the address of the shop's website.</summary>
    public Uri? Address { get; init; }

    /// <summary>Gets the code of the currency of the prices.</summary>
    /// <remarks>Only for Shopify, whose answers don't contain the currency.</remarks>
    public string? Currency { get; init; }
}
