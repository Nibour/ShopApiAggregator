using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;

namespace ShopApiAggregator.Infrastructure.Shops;

/// <summary>Reads the shops from the settings.</summary>
/// <param name="settings">Contains the shops.</param>
internal sealed class ShopRepository(IOptions<ShopCatalogSettings> settings) : IShopRepository
{
    /// <inheritdoc/>
    public Task<IReadOnlyList<Shop>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Shop>>(settings.Value.Shops
            .Select(shop => new Shop(shop.Name, shop.Kind, shop.Address, shop.Currency))
            .ToList());
}
