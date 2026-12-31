using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ShopApiAggregator.Application.Offers;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;
using ShopApiAggregator.Domain.Offers;
using TUnit.Assertions.Enums;

namespace ShopApiAggregator.Application.Tests.Offers;

public class OfferSearchTests
{
    private static readonly IOptions<CacheLifetimes> Lifetimes = Options.Create(new CacheLifetimes
    {
        ShopResults = TimeSpan.FromMinutes(10),
        ExchangeRates = TimeSpan.FromHours(6),
        Currencies = TimeSpan.FromHours(5)
    });

    private static readonly OfferQuery Query = new(
        Search: "rtx 5070",
        Shop: null,
        Category: null,
        Currency: "EUR",
        MinPrice: null,
        MaxPrice: null,
        InStock: null,
        SortBy: OfferSort.Relevance,
        Descending: false);

    private readonly IShopRepository shopRepository = Substitute.For<IShopRepository>();
    private readonly IShopConnector connector = Substitute.For<IShopConnector>();
    private readonly IShopConnector otherConnector = Substitute.For<IShopConnector>();
    private readonly IExchangeRateSource rateSource = Substitute.For<IExchangeRateSource>();
    private readonly FakeGateway gateway = new();

    public OfferSearchTests()
    {
        connector.Kind.Returns(ShopKind.Shopify);
        otherConnector.Kind.Returns(ShopKind.WooCommerce);
        rateSource.Name.Returns("Rates");
        rateSource.GetRatesAsync(Arg.Any<CancellationToken>()).Returns(
            new ExchangeRates(new Dictionary<string, decimal> { ["EUR"] = 1m, ["INR"] = 100m }));
    }

    [Test]
    public async Task SearchAsync_SeveralShops_StartsAllAtOnce()
    {
        var release = new TaskCompletionSource();
        var started = new List<string>();
        var first = Shop("A");
        var second = Shop("B");
        connector.SearchAsync(first, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => WaitAsync<IReadOnlyList<Offer>>("A", []));
        connector.SearchAsync(second, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => WaitAsync<IReadOnlyList<Offer>>("B", []));
        rateSource.GetRatesAsync(Arg.Any<CancellationToken>()).Returns(_ => WaitAsync("Rates", ExchangeRates.None));

        var search = Create(first, second).SearchAsync(Query, CancellationToken.None);
        var startedBeforeAnyFinished = started.ToList();
        release.SetResult();
        await search;

        await Assert.That(startedBeforeAnyFinished).IsEquivalentTo(["A", "B", "Rates"]);

        async Task<T> WaitAsync<T>(string name, T result)
        {
            started.Add(name);
            await release.Task;

            return result;
        }
    }

    [Test]
    public async Task SearchAsync_AnyShop_IsAskedThroughTheGatewayWithNormalisedText()
    {
        var shop = Shop("A");

        await Create(shop).SearchAsync(Query with { Search = " RTX   5070 " }, CancellationToken.None);

        await connector.Received(1).SearchAsync(shop, "rtx 5070", Arg.Any<CancellationToken>());
        await Assert.That(gateway.Calls).IsEquivalentTo(
        [
            ("A", "offers:rtx 5070", TimeSpan.FromMinutes(10)),
            ("Rates", "rates", TimeSpan.FromHours(6))
        ]);
    }

    [Test]
    public async Task SearchAsync_ShopsOfTwoSystems_UsesTheConnectorOfEach()
    {
        var first = Shop("A", Offer("A1"));
        var second = first with { Name = "B", Kind = ShopKind.WooCommerce };
        otherConnector.SearchAsync(second, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns([Offer("B1")]);

        var offers = await Create(first, second).SearchAsync(Query, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["A1", "B1"]);
    }

    [Test]
    public async Task SearchAsync_ShopFails_ReturnsOtherOffers()
    {
        var broken = Shop("A");
        connector.SearchAsync(broken, Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException());

        var offers = await Create(broken, Shop("B", Offer("B1"))).SearchAsync(Query, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["B1"]);
    }

    [Test]
    public async Task SearchAsync_RatesAvailable_ConvertsPrices()
    {
        var offers = await Create(Shop("A", Offer("A1", price: 5000m))).SearchAsync(Query, CancellationToken.None);

        await Assert.That(offers.Single().ConvertedPrice).IsEqualTo(50m);
        await Assert.That(offers.Single().ConvertedCurrency).IsEqualTo("EUR");
        await Assert.That(offers.Single().Offer.Price).IsEqualTo(5000m);
    }

    [Test]
    [Arguments("EUR", null)]
    [Arguments("INR", 5000)]
    public async Task SearchAsync_RatesUnavailable_ConvertsOnlyTheSameCurrency(string currency, int? expected)
    {
        rateSource.GetRatesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());

        var offers = await Create(Shop("A", Offer("A1", price: 5000m)))
            .SearchAsync(Query with { Currency = currency }, CancellationToken.None);

        await Assert.That(offers.Single().ConvertedPrice).IsEqualTo((decimal?)expected);
    }

    [Test]
    public async Task SearchAsync_ShopGiven_CallsOnlyThatShop()
    {
        var other = Shop("Kryptronix", Offer("K1"));

        var offers = await Create(other, Shop("EliteHubs", Offer("E1")))
            .SearchAsync(Query with { Shop = "elitehubs" }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["E1"]);
        await connector.DidNotReceive().SearchAsync(other, Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task SearchAsync_CategoryGiven_MatchesPartOfText()
    {
        var shop = Shop(
            "A",
            Offer("1", category: "Graphic Card"),
            Offer("2", category: "Graphic Cards"),
            Offer("3", category: "Nvidia GeForce Graphics Card"),
            Offer("4", category: "Ready To Ship Gaming"),
            Offer("5", category: ""));

        var offers = await Create(shop).SearchAsync(Query with { Category = "graphic" }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["1", "2", "3"]);
    }

    [Test]
    public async Task SearchAsync_PriceRange_IsInclusiveInChosenCurrency()
    {
        var shop = Shop(
            "A",
            Offer("below", price: 999m),
            Offer("lowest", price: 1000m),
            Offer("highest", price: 2000m),
            Offer("above", price: 2001m),
            Offer("unconverted", price: 15m, currency: "XXX"));

        var offers = await Create(shop).SearchAsync(Query with { MinPrice = 10m, MaxPrice = 20m }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["lowest", "highest"]);
    }

    [Test]
    [Arguments(1, null)]
    [Arguments(null, 100)]
    public async Task SearchAsync_OnePriceLimit_DropsUnconvertedOffers(int? minPrice, int? maxPrice)
    {
        var shop = Shop("A", Offer("converted", price: 5000m), Offer("unconverted", price: 50m, currency: "XXX"));

        var offers = await Create(shop)
            .SearchAsync(Query with { MinPrice = minPrice, MaxPrice = maxPrice }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["converted"]);
    }

    [Test]
    [Arguments(true, "in stock")]
    [Arguments(false, "sold out")]
    public async Task SearchAsync_InStockGiven_KeepsMatching(bool inStock, string expected)
    {
        var shop = Shop("A", Offer("in stock", inStock: true), Offer("sold out", inStock: false));

        var offers = await Create(shop).SearchAsync(Query with { InStock = inStock }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo([expected]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SearchAsync_Relevance_InterleavesShops(bool descending)
    {
        var search = Create(Shop("A", Offer("A1"), Offer("A2"), Offer("A3")), Shop("B", Offer("B1")));

        var offers = await search.SearchAsync(Query with { Descending = descending }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(["A1", "B1", "A2", "A3"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false, new[] { "cheap", "expensive", "unconverted" })]
    [Arguments(true, new[] { "expensive", "cheap", "unconverted" })]
    public async Task SearchAsync_SortByPrice_PutsMissingPricesLast(bool descending, string[] expected)
    {
        var shop = Shop(
            "A",
            Offer("unconverted", price: 1m, currency: "XXX"),
            Offer("expensive", price: 9000m),
            Offer("cheap", price: 100m));

        var offers = await Create(shop)
            .SearchAsync(Query with { SortBy = OfferSort.Price, Descending = descending }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false, new[] { "alpha", "Beta", "gamma" })]
    [Arguments(true, new[] { "gamma", "Beta", "alpha" })]
    public async Task SearchAsync_SortByName_IgnoresCase(bool descending, string[] expected)
    {
        var shop = Shop("A", Offer("gamma"), Offer("alpha"), Offer("Beta"));

        var offers = await Create(shop)
            .SearchAsync(Query with { SortBy = OfferSort.Name, Descending = descending }, CancellationToken.None);

        await Assert.That(Names(offers)).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    [Test]
    public async Task SearchAsync_CallerLeaves_ThrowsOperationCanceled()
    {
        using var caller = new CancellationTokenSource();
        var shop = Shop("A");
        connector.SearchAsync(shop, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(async call =>
        {
            await Task.Delay(Timeout.Infinite, call.Arg<CancellationToken>());

            return (IReadOnlyList<Offer>)[];
        });

        var search = Create(shop).SearchAsync(Query, caller.Token);
        await caller.CancelAsync();

        await Assert.That(async () => await search).Throws<OperationCanceledException>();
    }

    private static Offer Offer(
        string name, decimal price = 100m, string currency = "INR", string category = "", bool inStock = true) =>
        new("Shop", name, category, price, currency, inStock, new Uri("https://shop.test/product"));

    private static IEnumerable<string> Names(IEnumerable<PricedOffer> offers) => offers.Select(offer => offer.Offer.Name);

    /// <summary>Creates a shop that always finds the same offers.</summary>
    private Shop Shop(string name, params Offer[] offers)
    {
        var shop = new Shop(name, ShopKind.Shopify, new Uri("https://shop.test/"), "INR");
        connector.SearchAsync(shop, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(offers);

        return shop;
    }

    private OfferSearch Create(params Shop[] shops)
    {
        shopRepository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(shops);

        return new OfferSearch(shopRepository, [connector, otherConnector], rateSource, gateway, Lifetimes);
    }
}
