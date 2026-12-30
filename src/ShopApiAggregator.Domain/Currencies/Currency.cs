namespace ShopApiAggregator.Domain.Currencies;

/// <summary>A currency that prices can be converted to.</summary>
/// <param name="Code">The upper-case, three-letter code, such as <c>NZD</c>.</param>
/// <param name="Name">The full name, such as <c>New Zealand Dollar</c>.</param>
public sealed record Currency(string Code, string Name);
