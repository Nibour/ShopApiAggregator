namespace ShopApiAggregator.Domain.Offers;

/// <summary>An offer together with its price in the currency the user chose.</summary>
/// <param name="Offer">The offer as the shop describes it.</param>
/// <param name="ConvertedPrice">The price in the chosen currency, or <see langword="null"/> if it can't be converted.</param>
/// <param name="ConvertedCurrency">The upper-case code of the chosen currency.</param>
/// <remarks>
/// Kept apart from <see cref="Offer"/> because an offer is the same for every user and can be shared,
/// while the converted price belongs to a single search.
/// </remarks>
public sealed record PricedOffer(Offer Offer, decimal? ConvertedPrice, string ConvertedCurrency);
