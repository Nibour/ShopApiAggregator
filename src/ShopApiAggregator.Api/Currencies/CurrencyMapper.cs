using Riok.Mapperly.Abstractions;
using ShopApiAggregator.Api.Currencies.Dto;
using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Api.Currencies;

/// <summary>Maps the currencies to the answer. Mapperly writes the code at build time.</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class CurrencyMapper
{
    /// <summary>Turns the currencies into the answer.</summary>
    /// <param name="currencies">The currencies.</param>
    /// <returns>The currencies in the answer.</returns>
    public static partial IReadOnlyList<CurrencyResponse> ToResponse(this IReadOnlyList<Currency> currencies);
}
