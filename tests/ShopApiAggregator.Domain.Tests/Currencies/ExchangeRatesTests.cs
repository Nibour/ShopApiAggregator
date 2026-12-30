using ShopApiAggregator.Domain.Currencies;

namespace ShopApiAggregator.Domain.Tests.Currencies;

public class ExchangeRatesTests
{
    private static readonly ExchangeRates Rates = new(new Dictionary<string, decimal>
    {
        ["EUR"] = 1m,
        ["INR"] = 99.73m,
        ["NZD"] = 1.9851m,
        ["USD"] = 1.0675m
    });

    [Test]
    public async Task Convert_ToBaseCurrency_DividesByRate()
    {
        var converted = Rates.Convert(3199m, "NZD", "EUR");

        await Assert.That(converted).IsEqualTo(1611.51m);
    }

    [Test]
    public async Task Convert_FromBaseCurrency_MultipliesByRate()
    {
        var converted = Rates.Convert(100m, "EUR", "USD");

        await Assert.That(converted).IsEqualTo(106.75m);
    }

    [Test]
    public async Task Convert_TwoOtherCurrencies_GoesThroughBaseCurrency()
    {
        var converted = Rates.Convert(107618m, "INR", "USD");

        await Assert.That(converted).IsEqualTo(1151.93m);
    }

    [Test]
    public async Task Convert_SmallAmount_RoundsOnlyTheResult()
    {
        var converted = Rates.Convert(1m, "NZD", "INR");

        await Assert.That(converted).IsEqualTo(50.24m);
    }

    [Test]
    public async Task Convert_HalfCent_RoundsUp()
    {
        var rates = new ExchangeRates(new Dictionary<string, decimal> { ["EUR"] = 1m, ["AAA"] = 1m });

        var converted = rates.Convert(0.125m, "EUR", "AAA");

        await Assert.That(converted).IsEqualTo(0.13m);
    }

    [Test]
    public async Task Convert_SameCurrency_ReturnsAmountUnchanged()
    {
        var converted = Rates.Convert(10.005m, "INR", "INR");

        await Assert.That(converted).IsEqualTo(10.005m);
    }

    [Test]
    public async Task Convert_SameCurrencyWithoutRates_ReturnsAmountUnchanged()
    {
        var converted = ExchangeRates.None.Convert(10.005m, "INR", "INR");

        await Assert.That(converted).IsEqualTo(10.005m);
    }

    [Test]
    [Arguments("inr", "USD")]
    [Arguments("INR", "usd")]
    public async Task Convert_LowerCaseCode_FindsRate(string from, string to)
    {
        var converted = Rates.Convert(107618m, from, to);

        await Assert.That(converted).IsEqualTo(1151.93m);
    }

    [Test]
    public async Task Convert_LowerCaseRates_FindsRate()
    {
        var rates = new ExchangeRates(new Dictionary<string, decimal> { ["eur"] = 1m, ["usd"] = 1.0675m });

        var converted = rates.Convert(100m, "EUR", "USD");

        await Assert.That(converted).IsEqualTo(106.75m);
    }

    [Test]
    public async Task Convert_SameCurrencyInDifferentCase_ReturnsAmountUnchanged()
    {
        var converted = Rates.Convert(10.005m, "inr", "INR");

        await Assert.That(converted).IsEqualTo(10.005m);
    }

    [Test]
    [Arguments("INR", "XXX")]
    [Arguments("XXX", "INR")]
    public async Task Convert_RateMissing_ReturnsNull(string from, string to)
    {
        var converted = Rates.Convert(1m, from, to);

        await Assert.That(converted).IsNull();
    }

    [Test]
    public async Task Convert_AmountTooLarge_ReturnsNull()
    {
        var converted = Rates.Convert(decimal.MaxValue, "NZD", "INR");

        await Assert.That(converted).IsNull();
    }

    [Test]
    public async Task Convert_NoRates_ReturnsNull()
    {
        var converted = ExchangeRates.None.Convert(1m, "INR", "EUR");

        await Assert.That(converted).IsNull();
    }
}
