using Refit;
using ShopApiAggregator.Domain.Currencies;
using ShopApiAggregator.Infrastructure.Currencies.Frankfurter;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Tests.Currencies;

public class FrankfurterSourceTests
{
    [Test]
    public async Task GetRatesAsync_Rates_ReturnsThemAgainstEuro()
    {
        using var api = new FakeApi("""
            [{"date":"2026-12-30","base":"EUR","quote":"EUR","rate":1.0},{"date":"2026-12-29","base":"EUR","quote":"INR","rate":99.73},{"date":"2026-12-29","base":"EUR","quote":"BAD","rate":0},{"date":"2026-12-29","base":"EUR","quote":"NEG","rate":-1}]
            """);

        var rates = await CreateSource(api).GetRatesAsync(CancellationToken.None);

        await Assert.That(api.RequestedUrl).IsEqualTo("https://api.test/v2/rates?base=EUR");
        await Assert.That(api.RequestedSource).IsEqualTo("Frankfurter");
        await Assert.That(rates.Rates).IsEquivalentTo(new Dictionary<string, decimal> { ["EUR"] = 1m, ["INR"] = 99.73m });
    }

    [Test]
    public async Task GetRatesAsync_EuroNotListed_AddsIt()
    {
        using var api = new FakeApi("""[{"date":"2026-12-29","base":"EUR","quote":"INR","rate":99.73}]""");

        var rates = await CreateSource(api).GetRatesAsync(CancellationToken.None);

        await Assert.That(rates.Rates).IsEquivalentTo(new Dictionary<string, decimal> { ["EUR"] = 1m, ["INR"] = 99.73m });
    }

    [Test]
    [Arguments("[]")]
    [Arguments("""[{"date":"2026-12-30","base":"EUR","quote":"EUR","rate":1.0}]""")]
    [Arguments("""[{"date":"2026-12-29","base":"EUR","quote":"INR","rate":0}]""")]
    public async Task GetRatesAsync_NoUsableRates_Throws(string answer)
    {
        using var api = new FakeApi(answer);
        var source = CreateSource(api);

        await Assert.That(() => source.GetRatesAsync(CancellationToken.None)).Throws<InvalidDataException>();
    }

    [Test]
    [Arguments("{}")]
    [Arguments("""[{"date":"2026-12-29","base":"EUR","rate":99.73}]""")]
    public async Task GetRatesAsync_UnexpectedJson_Throws(string answer)
    {
        using var api = new FakeApi(answer);
        var source = CreateSource(api);

        await Assert.That(() => source.GetRatesAsync(CancellationToken.None)).Throws<ApiException>();
    }

    [Test]
    public async Task GetCurrenciesAsync_MixedTypes_ReturnsOnlyCurrencies()
    {
        using var api = new FakeApi("""
            [{"iso_code":"NZD","name":"New Zealand Dollar","type":"currency"},{"iso_code":"BTC","name":"Bitcoin","type":"crypto"},{"iso_code":"XAU","name":"Gold","type":"metal"}]
            """);

        var currencies = await CreateSource(api).GetCurrenciesAsync(CancellationToken.None);

        await Assert.That(api.RequestedUrl).IsEqualTo("https://api.test/v2/currencies");
        await Assert.That(api.RequestedSource).IsEqualTo("Frankfurter");
        await Assert.That(currencies).IsEquivalentTo([new Currency("NZD", "New Zealand Dollar")]);
    }

    [Test]
    [Arguments("[]")]
    [Arguments("""[{"iso_code":"XAU","name":"Gold","type":"metal"}]""")]
    public async Task GetCurrenciesAsync_NoCurrencies_Throws(string answer)
    {
        using var api = new FakeApi(answer);
        var source = CreateSource(api);

        await Assert.That(() => source.GetCurrenciesAsync(CancellationToken.None)).Throws<InvalidDataException>();
    }

    private static FrankfurterSource CreateSource(FakeApi api) =>
        new(api.CreateClient<IFrankfurterApi>(SourceJson.SnakeCase));
}
