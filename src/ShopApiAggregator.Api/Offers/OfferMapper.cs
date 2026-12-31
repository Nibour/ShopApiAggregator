using System.ComponentModel;
using Riok.Mapperly.Abstractions;
using ShopApiAggregator.Api.Offers.Dto;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Api.Offers;

/// <summary>Maps the request and the answer of an offer search. Mapperly writes the code at build time.</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class OfferMapper
{
    /// <summary>Turns the parameters into a query.</summary>
    /// <param name="request">The parameters.</param>
    /// <returns>The query.</returns>
    [MapProperty(nameof(OfferRequest.SortOrder), nameof(OfferQuery.Descending))]
    public static partial OfferQuery ToQuery(this OfferRequest request);

    /// <summary>Turns the offers into the answer.</summary>
    /// <param name="offers">The offers.</param>
    /// <returns>The offers in the answer.</returns>
    public static partial IReadOnlyList<OfferResponse> ToResponse(this IReadOnlyList<PricedOffer> offers);

    /// <summary>Puts the offer and its converted price on one level.</summary>
    /// <param name="offer">The offer.</param>
    /// <returns>The offer in the answer.</returns>
    [MapNestedProperties(nameof(PricedOffer.Offer))]
    private static partial OfferResponse ToResponse(PricedOffer offer);

    /// <summary>Turns the direction into the only thing the query needs to know.</summary>
    /// <param name="direction">The direction.</param>
    /// <returns><see langword="true"/> for descending.</returns>
    private static bool IsDescending(ListSortDirection direction) => direction == ListSortDirection.Descending;
}
