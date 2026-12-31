using System.Net;
using System.Text;
using System.Text.Json;
using Refit;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Tests;

/// <summary>An external API that always gives the same answer.</summary>
internal sealed class FakeApi(string answer) : IDisposable
{
    private readonly FakeHttpHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(answer, Encoding.UTF8, "application/json")
    });

    public string RequestedUrl => handler.Requests.Single().RequestUri?.AbsoluteUri ?? string.Empty;

    /// <summary>Gets the name under which the statistics would count the request.</summary>
    public string? RequestedSource => handler.Requests.Single().Options
        .TryGetValue(new HttpRequestOptionsKey<string>(StatisticsHandler.Source), out var source) ? source : null;

    /// <summary>Creates the Refit client of this API.</summary>
    public TApi CreateClient<TApi>(JsonSerializerOptions json) => RestService.ForGenerated<TApi>(
        new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("https://api.test/") },
        new RefitSettings(new SystemTextJsonContentSerializer(json)));

    public void Dispose() => handler.Dispose();
}
