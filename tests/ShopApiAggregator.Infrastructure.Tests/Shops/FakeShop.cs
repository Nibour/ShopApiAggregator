using Microsoft.Extensions.Logging.Testing;
using ShopApiAggregator.Infrastructure.Shops;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

/// <summary>What a connector needs, with a shop that always gives the same answer.</summary>
internal sealed class FakeShop : IDisposable
{
    public FakeShop(string answer)
    {
        Api = new FakeApi(answer);
        Reader = new ProductReader(Logger);
    }

    public FakeApi Api { get; }

    public FakeLogger<ProductReader> Logger { get; } = new();

    public ProductReader Reader { get; }

    public string RequestedUrl => Api.RequestedUrl;

    public void Dispose() => Api.Dispose();
}
