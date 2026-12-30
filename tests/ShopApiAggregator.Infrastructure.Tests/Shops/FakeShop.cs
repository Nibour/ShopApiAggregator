using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using ShopApiAggregator.Infrastructure.Shops;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

/// <summary>What a connector needs, with a shop that always gives the same answer.</summary>
internal sealed class FakeShop : IDisposable
{
    private readonly FakeHttpHandler _handler;

    public FakeShop(string address, string answer)
    {
        _handler = new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(answer, Encoding.UTF8, "application/json")
        });
        Clients = Substitute.For<IHttpClientFactory>();
        Clients.CreateClient("Shop").Returns(
            _ => new HttpClient(_handler, disposeHandler: false) { BaseAddress = new Uri(address) });
        Reader = new ProductReader(Logger);
    }

    public IHttpClientFactory Clients { get; }

    public FakeLogger<ProductReader> Logger { get; } = new();

    public ProductReader Reader { get; }

    public string RequestedUrl => _handler.Requests.Single().RequestUri?.AbsoluteUri ?? string.Empty;

    public void Dispose() => _handler.Dispose();
}
