using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace ShopApiAggregator.Api.Tests;

/// <summary>Answers for the shops and Frankfurter, so that no test uses the network.</summary>
internal sealed class FakeExternalApis : HttpMessageHandler
{
    public const string ComputerLounge = "www.computerlounge.co.nz";
    public const string EliteHubs = "elitehubs.com";
    public const string Kryptronix = "kryptronix.in";
    public const string Frankfurter = "api.frankfurter.dev";

    public static readonly IReadOnlyList<string> Shops = [ComputerLounge, EliteHubs, Kryptronix];

    private readonly ConcurrentDictionary<string, Func<Uri, HttpResponseMessage>> answers = new()
    {
        [ComputerLounge] = _ => Json("""
            {"resources":{"results":{"products":[
             {"title":"ASUS GeForce RTX 5070 Ti TUF","type":"Nvidia GeForce Graphics Card","price":"3199.00","available":true,"url":"/products/asus-tuf?_pos=1"},
             {"title":"Prism RTX 5070 Gaming PC","type":"Ready To Ship Gaming","price":"3999.00","available":true,"url":"/products/prism?_pos=2"}]}}}
            """),
        [EliteHubs] = _ => Json("""
            {"resources":{"results":{"products":[
             {"title":"MSI GeForce RTX 5070 Shadow","type":"Graphic Card","price":"107618.00","available":true,"url":"/products/msi-shadow?_pos=1"}]}}}
            """),
        [Kryptronix] = _ => Json("""
            [{"name":"Zotac RTX 5070 Solid","permalink":"https://kryptronix.in/product/zotac/","is_in_stock":false,"prices":{"price":"7499000","currency_code":"INR","currency_minor_unit":2},"categories":[{"name":"Graphic Cards"}]}]
            """),
        [Frankfurter] = address => Json(address.AbsolutePath == "/v2/currencies"
            ? """
              [{"iso_code":"XAU","name":"Gold","type":"metal"},{"iso_code":"USD","name":"United States Dollar","type":"currency"},{"iso_code":"BTC","name":"Bitcoin","type":"crypto"},{"iso_code":"INR","name":"Indian Rupee","type":"currency"},{"iso_code":"EUR","name":"Euro","type":"currency"}]
              """
            : """
              [{"base":"EUR","quote":"EUR","rate":1.0},{"base":"EUR","quote":"INR","rate":99.73},{"base":"EUR","quote":"NZD","rate":1.9851},{"base":"EUR","quote":"USD","rate":1.0675}]
              """)
    };

    private readonly ConcurrentDictionary<string, int> requests = new();

    public int TotalRequests => requests.Values.Sum();

    public int CountRequests(string host) => requests.GetValueOrDefault(host);

    public void Fail(string host) =>
        answers[host] = _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

    public void SendHtml(string host) => answers[host] = _ => new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent("<html>Back soon</html>", Encoding.UTF8, "text/html")
    };

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var address = request.RequestUri ?? throw new InvalidOperationException("The request has no address.");
        requests.AddOrUpdate(address.Host, 1, (_, count) => count + 1);
        var response = answers.TryGetValue(address.Host, out var answer)
            ? answer(address)
            : throw new InvalidOperationException($"Unexpected request to {address}.");
        response.RequestMessage = request;

        return Task.FromResult(response);
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };
}
