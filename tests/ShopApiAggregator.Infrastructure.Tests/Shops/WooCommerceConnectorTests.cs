using Microsoft.Extensions.Logging;
using Refit;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Shops.WooCommerce;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

public class WooCommerceConnectorTests
{
    private const string Address = "https://kryptronix.in/";

    private const string Products = """
        [{"name":"Zotac RTX 5070 Solid &#8211; 12GB","permalink":"https://kryptronix.in/product/zotac-rtx-5070/","is_in_stock":false,"prices":{"price":"7499000","currency_code":"INR","currency_minor_unit":2},"categories":[{"name":"Graphic Cards"},{"name":"Zotac"}]},
         {"name":"No category","permalink":"https://kryptronix.in/product/none/","is_in_stock":true,"prices":{"price":"500","currency_code":"JPY","currency_minor_unit":0},"categories":[]},
         {"name":"Call for price","permalink":"https://kryptronix.in/product/call/","is_in_stock":true,"prices":{"price":"","currency_code":"INR","currency_minor_unit":2},"categories":[]},
         {"name":"Free","permalink":"https://kryptronix.in/product/free/","is_in_stock":true,"prices":{"price":"0","currency_code":"INR","currency_minor_unit":2},"categories":[]},
         {"name":"No prices","permalink":"https://kryptronix.in/product/no-prices/","is_in_stock":true,"categories":[]}]
        """;

    [Test]
    public async Task SearchAsync_Products_ReturnsOffers()
    {
        using var shop = new FakeShop(Products);

        var offers = await SearchAsync(shop);

        await Assert.That(offers).IsEquivalentTo([
            new Offer(
                "Shop",
                "Zotac RTX 5070 Solid – 12GB",
                "Graphic Cards",
                74990.00m,
                "INR",
                InStock: false,
                new Uri("https://kryptronix.in/product/zotac-rtx-5070/")),
            new Offer(
                "Shop",
                "No category",
                string.Empty,
                500m,
                "JPY",
                InStock: true,
                new Uri("https://kryptronix.in/product/none/"))
        ]);
    }

    [Test]
    public async Task SearchAsync_BrokenOrUnpricedProducts_SkipsAndLogsThem()
    {
        using var shop = new FakeShop(Products);

        var offers = await SearchAsync(shop);

        await Assert.That(offers.Count).IsEqualTo(2);
        var logs = shop.Logger.Collector.GetSnapshot();
        await Assert.That(logs.Count).IsEqualTo(3);
        await Assert.That(logs.All(log => log.Level == LogLevel.Warning && log.Message.Contains("Shop"))).IsTrue();
    }

    [Test]
    public async Task SearchAsync_LowerCaseCurrencyAndEncodedCategory_ReturnsThemReadable()
    {
        using var shop = new FakeShop("""
            [{"name":"Fan","permalink":"https://kryptronix.in/product/fan/","is_in_stock":true,"prices":{"price":"100","currency_code":"inr","currency_minor_unit":2},"categories":[{"name":"Fans &amp; Cooling"}]}]
            """);

        var offer = (await SearchAsync(shop)).Single();

        await Assert.That(offer.Currency).IsEqualTo("INR");
        await Assert.That(offer.Category).IsEqualTo("Fans & Cooling");
    }

    [Test]
    public async Task SearchAsync_ImpossibleMinorUnit_SkipsTheProduct()
    {
        using var shop = new FakeShop("""
            [{"name":"Fan","permalink":"https://kryptronix.in/product/fan/","is_in_stock":true,"prices":{"price":"100","currency_code":"INR","currency_minor_unit":99},"categories":[]}]
            """);

        await Assert.That(await SearchAsync(shop)).IsEmpty();
        await Assert.That(shop.Logger.Collector.Count).IsEqualTo(1);
    }

    [Test]
    public async Task SearchAsync_NoProducts_ReturnsEmptyList()
    {
        using var shop = new FakeShop("[]");

        await Assert.That(await SearchAsync(shop)).IsEmpty();
    }

    [Test]
    public async Task SearchAsync_UnexpectedJson_Throws()
    {
        using var shop = new FakeShop("""{"code":"error"}""");

        await Assert.That(() => SearchAsync(shop)).Throws<ApiException>();
    }

    [Test]
    public async Task SearchAsync_SpecialCharacters_AreEncoded()
    {
        using var shop = new FakeShop(Products);

        await SearchAsync(shop, "rtx 5070 & ü+");

        await Assert.That(shop.RequestedUrl).StartsWith("https://kryptronix.in/wp-json/wc/store/v1/products?");
        await Assert.That(shop.RequestedUrl).Contains("search=rtx%205070%20%26%20%C3%BC%2B");
        await Assert.That(shop.RequestedUrl).Contains("per_page=10");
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

        await Assert.That(shop.RequestedUrl).StartsWith("https://shop.test/en/wp-json/wc/store/v1/products?");
    }

    private static Task<IReadOnlyList<Offer>> SearchAsync(
        FakeShop shop, string search = "rtx 5070", string address = Address) =>
        new WooCommerceConnector(
                new Shop("Shop", new Uri(address)),
                shop.Api.CreateClient<IWooCommerceApi>(SourceJson.SnakeCase),
                shop.Reader)
            .SearchAsync(search, CancellationToken.None);
}
