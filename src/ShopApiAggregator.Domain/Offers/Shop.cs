namespace ShopApiAggregator.Domain.Offers;

/// <summary>A shop that can be searched.</summary>
/// <param name="Name">The name that identifies the shop.</param>
/// <param name="Website">The address of the shop's website.</param>
public sealed record Shop(string Name, Uri Website);
