using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Application.Sources;

/// <summary>Searches the shops that run on one shop system.</summary>
public interface IShopConnector
{
    /// <summary>Gets the shop system this connector is for.</summary>
    ShopKind Kind { get; }

    /// <summary>Searches a shop through its external API.</summary>
    /// <param name="shop">The shop.</param>
    /// <param name="search">The text to search for.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The shop's offers in the shop's own order, or an empty list if it found nothing.</returns>
    /// <remarks>Throws when the shop can't be reached or gives an unusable answer.</remarks>
    Task<IReadOnlyList<Offer>> SearchAsync(Shop shop, string search, CancellationToken cancellationToken);
}
