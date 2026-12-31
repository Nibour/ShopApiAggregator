namespace ShopApiAggregator.Api.Currencies.Dto;

/// <summary>The currencies prices can be compared in.</summary>
/// <param name="Currencies">The currencies, sorted by code.</param>
public sealed record CurrenciesResponse(IReadOnlyList<CurrencyResponse> Currencies);
