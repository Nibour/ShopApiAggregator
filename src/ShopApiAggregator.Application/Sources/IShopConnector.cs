using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Application.Sources;

/// <summary>Searches one shop through its external API.</summary>
public interface IShopConnector
{
    /// <summary>Gets the shop this connector searches.</summary>
    Shop Shop { get; }

    /// <summary>Searches the shop.</summary>
    /// <param name="search">The text to search for.</param>
    /// <param name="cancellationToken">Cancels the search.</param>
    /// <returns>The shop's offers in the shop's own order, or an empty list if it found nothing.</returns>
    /// <remarks>Throws when the shop can't be reached or gives an unusable answer.</remarks>
    Task<IReadOnlyList<Offer>> SearchAsync(string search, CancellationToken cancellationToken);
}
