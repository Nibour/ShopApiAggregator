using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Application.Statistics;

namespace ShopApiAggregator.Application.Tests;

public class ApplicationRegistrationTests
{
    [Test]
    public async Task AddApplication_CacheSettingsGiven_UsesThem()
    {
        var lifetimes = ReadLifetimes(
            ("Cache:ShopResults", "00:01:00"), ("Cache:ExchangeRates", "02:00:00"), ("Cache:Currencies", "03:00:00"));

        await Assert.That(lifetimes).IsEqualTo(new CacheLifetimes
        {
            ShopResults = TimeSpan.FromMinutes(1),
            ExchangeRates = TimeSpan.FromHours(2),
            Currencies = TimeSpan.FromHours(3)
        });
    }

    [Test]
    public async Task AddApplication_NoCacheSettings_UsesDefaults()
    {
        var lifetimes = ReadLifetimes();

        await Assert.That(lifetimes).IsEqualTo(new CacheLifetimes
        {
            ShopResults = TimeSpan.FromMinutes(10),
            ExchangeRates = TimeSpan.FromHours(6),
            Currencies = TimeSpan.FromHours(6)
        });
    }

    [Test]
    public async Task AddApplication_NoStatisticsSettings_UsesDefaults()
    {
        await using var provider = CreateProvider();

        await Assert.That(provider.GetRequiredService<IOptions<StatisticsSettings>>().Value)
            .IsEqualTo(new StatisticsSettings { FastBelowMs = 100, SlowAboveMs = 200 });
        await Assert.That(provider.GetRequiredService<IOptions<AnomalySettings>>().Value).IsEqualTo(new AnomalySettings
        {
            Interval = TimeSpan.FromMinutes(1),
            Window = TimeSpan.FromMinutes(5),
            PercentAbove = 50,
            MinimumRequests = 3
        });
    }

    [Test]
    [Arguments("Cache:ShopResults", "00:00:00", "ShopResults must be above zero")]
    [Arguments("Cache:ExchangeRates", "-00:01:00", "ExchangeRates must be above zero")]
    [Arguments("Cache:Currencies", "00:00:00", "Currencies must be above zero")]
    [Arguments("Statistics:FastBelowMs", "0", "FastBelowMs must be above zero")]
    [Arguments("Statistics:SlowAboveMs", "0", "SlowAboveMs must be above zero")]
    [Arguments("Anomalies:Interval", "00:00:00", "Interval must be above zero")]
    [Arguments("Anomalies:Window", "-00:01:00", "Window must be above zero")]
    [Arguments("Anomalies:PercentAbove", "0", "PercentAbove must be above zero")]
    [Arguments("Anomalies:MinimumRequests", "0", "MinimumRequests must be above zero")]
    [Arguments("Auth:TokenLifetime", "00:00:00", "TokenLifetime must be above zero")]
    public async Task AddApplication_SettingNotPositive_FailsAtStartupNamingTheSetting(
        string setting, string value, string problem)
    {
        await using var provider = CreateProvider((setting, value));
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate).Throws<OptionsValidationException>().WithMessageContaining(problem);
    }

    private static CacheLifetimes ReadLifetimes(params (string Setting, string Value)[] settings)
    {
        using var provider = CreateProvider(settings);

        return provider.GetRequiredService<IOptions<CacheLifetimes>>().Value;
    }

    private static ServiceProvider CreateProvider(params (string Setting, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Auth:Username"] = "demo",
                ["Auth:Password"] = "demo",
                ["Auth:SigningKey"] = "0123456789abcdef0123456789abcdef"
            })
            .AddInMemoryCollection(settings.Select(item => KeyValuePair.Create(item.Setting, (string?)item.Value)))
            .Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddApplication()
            .BuildServiceProvider();
    }
}
