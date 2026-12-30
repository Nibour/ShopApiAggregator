using System.Net;
using System.Text;

namespace ShopApiAggregator.Infrastructure.Tests;

/// <summary>Creates HTTP clients for one source that always gives the same answer.</summary>
internal sealed class FakeClientFactory(string source, string address, string answer) : IHttpClientFactory, IDisposable
{
    private readonly FakeHttpHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(answer, Encoding.UTF8, "application/json")
    });

    public string RequestedUrl => handler.Requests.Single().RequestUri?.AbsoluteUri ?? string.Empty;

    public HttpClient CreateClient(string name) => name == source
        ? new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri(address) }
        : throw new ArgumentException($"Unexpected client '{name}'.", nameof(name));

    public void Dispose() => handler.Dispose();
}
