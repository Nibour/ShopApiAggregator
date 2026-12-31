namespace ShopApiAggregator.Api.Shops.Dto;

/// <summary>A shop in the answer.</summary>
/// <param name="Name">The name, as used in the <c>shop</c> parameter of an offer search.</param>
/// <param name="Website">The address of its website.</param>
public sealed record ShopResponse(string Name, Uri Website);
