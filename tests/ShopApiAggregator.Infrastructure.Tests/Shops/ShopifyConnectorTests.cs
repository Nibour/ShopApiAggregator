using System.Text.Json;
using Microsoft.Extensions.Logging;
using Refit;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Shops.Shopify;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

public class ShopifyConnectorTests
{
    private const string Address = "https://elitehubs.com/";

    private const string Products = """
        {"resources":{"results":{"products":[
         {"title":"ASUS Prime Geforce RTX 5070 12GB NVIDIA Graphic Card","type":"Graphic Card","price":"114837.00","available":true,"url":"/products/asus-prime-geforce-rtx-5070?_pos=1&_ss=e"},
         {"title":"Broken product","type":"Graphic Card","price":"not a price","available":true,"url":"/products/broken"},
         {"title":"Call for price","type":"Graphic Card","price":"0.00","available":true,"url":"/products/call"},
         {"title":"No link","type":"Graphic Card","price":"10.00","available":true}]}}}
        """;

    [Test]
    public async Task SearchAsync_Products_ReturnsOffers()
    {
        using var shop = new FakeShop(Products);

        var offers = await SearchAsync(shop);

        await Assert.That(offers).IsEquivalentTo([
            new Offer(
                "Shop",
                "ASUS Prime Geforce RTX 5070 12GB NVIDIA Graphic Card",
                "Graphic Card",
                114837.00m,
                "INR",
                InStock: true,
                new Uri("https://elitehubs.com/products/asus-prime-geforce-rtx-5070"))
        ]);
    }

    [Test]
    public async Task SearchAsync_BrokenOrUnpricedProducts_SkipsAndLogsThem()
    {
        using var shop = new FakeShop(Products);

        var offers = await SearchAsync(shop);

        await Assert.That(offers.Count).IsEqualTo(1);
        var logs = shop.Logger.Collector.GetSnapshot();
        await Assert.That(logs.Count).IsEqualTo(3);
        await Assert.That(logs.All(log => log.Level == LogLevel.Warning && log.Message.Contains("Shop"))).IsTrue();
    }

    [Test]
    public async Task SearchAsync_NoReadableProduct_Throws()
    {
        using var shop = new FakeShop("""
            {"resources":{"results":{"products":[
             {"title":"Renamed price","type":"Graphic Card","amount":"10.00","available":true,"url":"/products/a"},
             {"title":"Renamed price","type":"Graphic Card","amount":"20.00","available":true,"url":"/products/b"}]}}}
            """);

        await Assert.That(() => SearchAsync(shop)).Throws<JsonException>();
    }

    [Test]
    public async Task SearchAsync_OnlyUnpricedProducts_ReturnsEmptyList()
    {
        using var shop = new FakeShop("""
            {"resources":{"results":{"products":[
             {"title":"Call for price","type":"Graphic Card","price":"0.00","available":true,"url":"/products/a"},
             {"title":"Call for price","type":"Graphic Card","price":"","available":true,"url":"/products/b"}]}}}
            """);

        await Assert.That(await SearchAsync(shop)).IsEmpty();
    }

    [Test]
    public async Task SearchAsync_LowerCaseCurrency_ReturnsUpperCase()
    {
        using var shop = new FakeShop(Products);

        var offers = await SearchAsync(shop, currency: "inr");

        await Assert.That(offers.Single().Currency).IsEqualTo("INR");
    }

    [Test]
    public async Task SearchAsync_NoCurrencyInTheSettings_ThrowsNamingTheShop()
    {
        using var shop = new FakeShop(Products);

        await Assert.That(() => SearchAsync(shop, currency: null))
            .Throws<InvalidOperationException>().WithMessageContaining("Shop needs a currency");
    }

    [Test]
    public async Task SearchAsync_NoProducts_ReturnsEmptyList()
    {
        using var shop = new FakeShop("""{"resources":{"results":{"products":[]}}}""");

        await Assert.That(await SearchAsync(shop)).IsEmpty();
    }

    [Test]
    [Arguments("{}")]
    [Arguments("""{"resources":{"results":{}}}""")]
    [Arguments("""{"resources":{"results":{"products":null}}}""")]
    public async Task SearchAsync_UnexpectedJson_Throws(string answer)
    {
        using var shop = new FakeShop(answer);

        await Assert.That(() => SearchAsync(shop)).Throws<ApiException>();
    }

    [Test]
    public async Task SearchAsync_SpecialCharacters_AreEncoded()
    {
        using var shop = new FakeShop(Products);

        await SearchAsync(shop, "rtx 5070 & ü+");

        await Assert.That(shop.RequestedUrl).StartsWith("https://elitehubs.com/search/suggest.json?");
        await Assert.That(shop.RequestedUrl).Contains("q=rtx%205070%20%26%20%C3%BC%2B");
        await Assert.That(Uri.UnescapeDataString(shop.RequestedUrl))
            .Contains("resources[type]=product&resources[limit]=10");
    }

    [Test]
    public async Task SearchAsync_Products_NamesTheShopInTheRequest()
    {
        using var shop = new FakeShop(Products);

        await SearchAsync(shop);

        await Assert.That(shop.Api.RequestedSource).IsEqualTo("Shop");
    }

    [Test]
    [Arguments("https://shop.test/en")]
    [Arguments("https://shop.test/en/")]
    public async Task SearchAsync_AddressWithPath_KeepsThePath(string address)
    {
        using var shop = new FakeShop(Products);

        await SearchAsync(shop, address: address);

        await Assert.That(shop.RequestedUrl).StartsWith("https://shop.test/en/search/suggest.json?");
    }

    private static Task<IReadOnlyList<Offer>> SearchAsync(
        FakeShop shop, string search = "rtx 5070", string? currency = "INR", string address = Address) =>
        new ShopifyConnector(shop.Api.CreateClient<IShopifyApi>(SourceJson.CamelCase), shop.Reader).SearchAsync(
            new Shop("Shop", ShopKind.Shopify, new Uri(address), currency), search, CancellationToken.None);
}
