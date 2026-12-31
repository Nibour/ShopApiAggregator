using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Application.Sources;

/// <summary>Knows the shops that can be searched.</summary>
public interface IShopRepository
{
    /// <summary>Gets all shops.</summary>
    /// <param name="cancellationToken">Cancels loading.</param>
    /// <returns>The shops, in the order they are shown.</returns>
    Task<IReadOnlyList<Shop>> GetAllAsync(CancellationToken cancellationToken);
}
