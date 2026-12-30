namespace ShopApiAggregator.Application.Offers;

/// <summary>What a user searches for, and how the offers are filtered and sorted.</summary>
/// <param name="Search">The text to search for.</param>
/// <param name="Shop">The only shop to search, or <see langword="null"/> for all shops.</param>
/// <param name="Category">Text the category must contain, or <see langword="null"/> for any category.</param>
/// <param name="Currency">The upper-case code of the currency to compare prices in.</param>
/// <param name="MinPrice">The lowest price in that currency, or <see langword="null"/> for no limit.</param>
/// <param name="MaxPrice">The highest price in that currency, or <see langword="null"/> for no limit.</param>
/// <param name="InStock">Whether offers must be in stock or out of stock, or <see langword="null"/> for both.</param>
/// <param name="SortBy">What to sort by.</param>
/// <param name="Descending">Whether to reverse the order. It has no effect on relevance.</param>
public sealed record OfferQuery(
    string Search,
    string? Shop,
    string? Category,
    string Currency,
    decimal? MinPrice,
    decimal? MaxPrice,
    bool? InStock,
    OfferSort SortBy,
    bool Descending);
