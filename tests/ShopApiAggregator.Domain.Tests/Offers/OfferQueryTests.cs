using ShopApiAggregator.Domain.Currencies;
using ShopApiAggregator.Domain.Offers;
using TUnit.Assertions.Enums;

namespace ShopApiAggregator.Domain.Tests.Offers;

public class OfferQueryTests
{
    private static readonly ExchangeRates Rates =
        new(new Dictionary<string, decimal> { ["EUR"] = 1m, ["INR"] = 100m });

    private static readonly OfferQuery Query = CreateQuery("EUR");

    [Test]
    public async Task Apply_RatesAvailable_ConvertsPrices()
    {
        var offer = Offer("1", price: 5000m);

        var offers = Query.Apply([[offer]], Rates);

        await Assert.That(offers).IsEquivalentTo([new PricedOffer(offer, 50m, "EUR")]);
    }

    [Test]
    public async Task Apply_LowerCaseCurrency_IsShownInUpperCase()
    {
        var offers = CreateQuery("eur").Apply([[Offer("1", price: 5000m)]], Rates);

        await Assert.That(offers.Single().ConvertedPrice).IsEqualTo(50m);
        await Assert.That(offers.Single().ConvertedCurrency).IsEqualTo("EUR");
    }

    [Test]
    public async Task Apply_NoOffers_ReturnsEmptyList()
    {
        await Assert.That(Query.Apply([], Rates)).IsEmpty();
        await Assert.That(Query.Apply([[], []], Rates)).IsEmpty();
    }

    [Test]
    [Arguments("graphic")]
    [Arguments(" graphic ")]
    public async Task Apply_CategoryGiven_MatchesPartOfText(string category)
    {
        Offer[] shop =
        [
            Offer("1", category: "Graphic Card"),
            Offer("2", category: "Graphic Cards"),
            Offer("3", category: "Nvidia GeForce Graphics Card"),
            Offer("4", category: "Ready To Ship Gaming"),
            Offer("5", category: "")
        ];

        var offers = (Query with { Category = category }).Apply([shop], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(["1", "2", "3"]);
    }

    [Test]
    public async Task Apply_PriceRange_IsInclusiveInChosenCurrency()
    {
        Offer[] shop =
        [
            Offer("below", price: 999m),
            Offer("lowest", price: 1000m),
            Offer("highest", price: 2000m),
            Offer("above", price: 2001m),
            Offer("unconverted", price: 15m, currency: "XXX")
        ];

        var offers = (Query with { MinPrice = 10m, MaxPrice = 20m }).Apply([shop], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(["lowest", "highest"]);
    }

    [Test]
    [Arguments(1, null)]
    [Arguments(null, 100)]
    public async Task Apply_OnePriceLimit_DropsUnconvertedOffers(int? minPrice, int? maxPrice)
    {
        Offer[] shop = [Offer("converted", price: 5000m), Offer("unconverted", price: 50m, currency: "XXX")];

        var offers = (Query with { MinPrice = minPrice, MaxPrice = maxPrice }).Apply([shop], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(["converted"]);
    }

    [Test]
    [Arguments(true, "in stock")]
    [Arguments(false, "sold out")]
    public async Task Apply_InStockGiven_KeepsMatching(bool inStock, string expected)
    {
        Offer[] shop = [Offer("in stock", inStock: true), Offer("sold out", inStock: false)];

        var offers = (Query with { InStock = inStock }).Apply([shop], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo([expected]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Apply_Relevance_InterleavesShops(bool descending)
    {
        var offers = (Query with { Descending = descending })
            .Apply([[Offer("A1"), Offer("A2"), Offer("A3")], [Offer("B1")]], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(["A1", "B1", "A2", "A3"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false, new[] { "cheap", "expensive", "unconverted" })]
    [Arguments(true, new[] { "expensive", "cheap", "unconverted" })]
    public async Task Apply_SortByPrice_PutsMissingPricesLast(bool descending, string[] expected)
    {
        Offer[] shop =
        [
            Offer("unconverted", price: 1m, currency: "XXX"),
            Offer("expensive", price: 9000m),
            Offer("cheap", price: 100m)
        ];

        var offers = (Query with { SortBy = OfferSort.Price, Descending = descending }).Apply([shop], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false, new[] { "alpha", "Beta", "gamma" })]
    [Arguments(true, new[] { "gamma", "Beta", "alpha" })]
    public async Task Apply_SortByName_IgnoresCase(bool descending, string[] expected)
    {
        Offer[] shop = [Offer("gamma"), Offer("alpha"), Offer("Beta")];

        var offers = (Query with { SortBy = OfferSort.Name, Descending = descending }).Apply([shop], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Apply_EqualPrices_StayInOrderOfRelevance(bool descending)
    {
        var offers = (Query with { SortBy = OfferSort.Price, Descending = descending })
            .Apply([[Offer("A1"), Offer("A2")], [Offer("B1")]], Rates);

        await Assert.That(Names(offers)).IsEquivalentTo(["A1", "B1", "A2"], CollectionOrdering.Matching);
    }

    private static OfferQuery CreateQuery(string currency) => new(
        Search: "rtx 5070",
        Shop: null,
        Category: null,
        Currency: currency,
        MinPrice: null,
        MaxPrice: null,
        InStock: null,
        SortBy: OfferSort.Relevance,
        Descending: false);

    private static Offer Offer(
        string name, decimal price = 100m, string currency = "INR", string category = "", bool inStock = true) =>
        new("Shop", name, category, price, currency, inStock, new Uri("https://shop.test/product"));

    private static IEnumerable<string> Names(IEnumerable<PricedOffer> offers) =>
        offers.Select(offer => offer.Offer.Name);
}
