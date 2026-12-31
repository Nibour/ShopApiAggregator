using Riok.Mapperly.Abstractions;
using ShopApiAggregator.Api.Shops.Dto;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Api.Shops;

/// <summary>Maps the shops to the answer. Mapperly writes the code at build time.</summary>
[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
internal static partial class ShopMapper
{
    /// <summary>Turns the shops into the answer.</summary>
    /// <param name="shops">The shops.</param>
    /// <returns>The shops in the answer.</returns>
    public static partial IReadOnlyList<ShopResponse> ToResponse(this IReadOnlyList<Shop> shops);
}
