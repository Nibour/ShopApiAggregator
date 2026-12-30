namespace ShopApiAggregator.Application.Offers;

/// <summary>What offers are sorted by.</summary>
public enum OfferSort
{
    /// <summary>How well they match the search, according to the shops.</summary>
    Relevance,

    /// <summary>The price in the chosen currency.</summary>
    Price,

    /// <summary>The product's name.</summary>
    Name
}
