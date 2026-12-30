using System.Net;
using System.Text;

namespace ShopApiAggregator.Infrastructure.Tests;

/// <summary>Creates HTTP clients for one source that always gives the same answer.</summary>
internal sealed class FakeClientFactory : IHttpClientFactory, IDisposable
{
    private readonly string _source;
    private readonly Uri _address;
    private readonly FakeHttpHandler _handler;

    public FakeClientFactory(string source, string address, string answer)
    {
        _source = source;
        _address = new Uri(address);
        _handler = new FakeHttpHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(answer, Encoding.UTF8, "application/json")
        });
    }

    public string RequestedUrl => _handler.Requests.Single().RequestUri?.AbsoluteUri ?? string.Empty;

    public HttpClient CreateClient(string name) => name == _source
        ? new HttpClient(_handler, disposeHandler: false) { BaseAddress = _address }
        : throw new ArgumentException($"Unexpected client '{name}'.", nameof(name));

    public void Dispose() => _handler.Dispose();
}
