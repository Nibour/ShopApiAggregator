using Microsoft.Extensions.Logging.Testing;
using ShopApiAggregator.Infrastructure.Shops;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

/// <summary>What a connector needs, with a shop that always gives the same answer.</summary>
internal sealed class FakeShop : IDisposable
{
    public FakeShop(string address, string answer)
    {
        Clients = new FakeClientFactory("Shop", address, answer);
        Reader = new ProductReader(Logger);
    }

    public FakeClientFactory Clients { get; }

    public FakeLogger<ProductReader> Logger { get; } = new();

    public ProductReader Reader { get; }

    public string RequestedUrl => Clients.RequestedUrl;

    public void Dispose() => Clients.Dispose();
}
