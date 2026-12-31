namespace ShopApiAggregator.Domain.Offers;

/// <summary>A shop that can be searched.</summary>
/// <param name="Name">The name that identifies the shop.</param>
/// <param name="Kind">The system the shop runs on.</param>
/// <param name="Website">The address of the shop's website.</param>
/// <param name="Currency">The code of the currency of the shop's prices, if its answers don't contain it.</param>
public sealed record Shop(string Name, ShopKind Kind, Uri Website, string? Currency);
