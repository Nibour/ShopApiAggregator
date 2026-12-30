namespace ShopApiAggregator.Api.Shops;

/// <summary>The shops that can be searched.</summary>
/// <param name="Shops">The shops.</param>
public sealed record ShopsResponse(IReadOnlyList<ShopResponse> Shops);
