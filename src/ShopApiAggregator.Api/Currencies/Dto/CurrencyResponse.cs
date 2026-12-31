namespace ShopApiAggregator.Api.Currencies.Dto;

/// <summary>A currency in the answer.</summary>
/// <param name="Code">The code, as used in the <c>currency</c> parameter of an offer search.</param>
/// <param name="Name">The name.</param>
public sealed record CurrencyResponse(string Code, string Name);
