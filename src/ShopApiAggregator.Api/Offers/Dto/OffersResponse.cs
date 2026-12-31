namespace ShopApiAggregator.Api.Offers.Dto;

/// <summary>The answer to an offer search.</summary>
/// <param name="Offers">The offers. A shop that is unavailable adds none.</param>
public sealed record OffersResponse(IReadOnlyList<OfferResponse> Offers);
