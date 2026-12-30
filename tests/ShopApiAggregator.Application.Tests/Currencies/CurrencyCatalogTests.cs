using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using ShopApiAggregator.Application.Currencies;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Application.Tests.Currencies;

public class CurrencyCatalogTests
{
    private static readonly IOptions<CacheLifetimes> Lifetimes = Options.Create(new CacheLifetimes
    {
        ShopResults = TimeSpan.FromMinutes(10),
        ExchangeRates = TimeSpan.FromHours(6),
        Currencies = TimeSpan.FromHours(5)
    });

    private readonly IExchangeRateSource source = Substitute.For<IExchangeRateSource>();
    private readonly FakeGateway gateway = new();
    private readonly CurrencyCatalog catalog;

    public CurrencyCatalogTests()
    {
        source.Name.Returns("Rates");
        source.GetCurrenciesAsync(Arg.Any<CancellationToken>()).Returns(
        [
            new Currency("USD", "United States Dollar"),
            new Currency("NZD", "New Zealand Dollar")
        ]);
        catalog = new CurrencyCatalog(source, gateway, Lifetimes);
    }

    [Test]
    public async Task GetAsync_Available_ReturnsCurrenciesSortedByCode()
    {
        var currencies = await catalog.GetAsync(CancellationToken.None);

        await Assert.That((currencies ?? []).Select(currency => currency.Code)).IsEquivalentTo(
            ["NZD", "USD"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(gateway.Calls).IsEquivalentTo([("Rates", "currencies", TimeSpan.FromHours(5))]);
    }

    [Test]
    public async Task GetAsync_Unavailable_ReturnsNull()
    {
        source.GetCurrenciesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());

        var currencies = await catalog.GetAsync(CancellationToken.None);

        await Assert.That(currencies).IsNull();
    }

    [Test]
    [Arguments("NZD", true)]
    [Arguments("nzd", true)]
    [Arguments("XXX", false)]
    public async Task IsAcceptedAsync_ListAvailable_AcceptsOnlyListedCodes(string code, bool expected)
    {
        var accepted = await catalog.IsAcceptedAsync(code, CancellationToken.None);

        await Assert.That(accepted).IsEqualTo(expected);
    }

    [Test]
    public async Task IsAcceptedAsync_Euro_IsAcceptedWithoutAskingTheSource()
    {
        var accepted = await catalog.IsAcceptedAsync("EUR", CancellationToken.None);

        await Assert.That(accepted).IsTrue();
        await Assert.That(gateway.Calls).IsEmpty();
    }

    [Test]
    [Arguments("ABC", true)]
    [Arguments("AB1", false)]
    [Arguments("AB", false)]
    [Arguments("ABCD", false)]
    public async Task IsAcceptedAsync_ListUnavailable_AcceptsAnyThreeLetters(string code, bool expected)
    {
        source.GetCurrenciesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(new HttpRequestException());

        var accepted = await catalog.IsAcceptedAsync(code, CancellationToken.None);

        await Assert.That(accepted).IsEqualTo(expected);
    }
}
