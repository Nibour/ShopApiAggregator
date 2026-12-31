using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Currencies;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Sources;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests;

/// <summary>Uses the <c>appsettings.json</c> of the Api project.</summary>
public class InfrastructureRegistrationTests
{
    [Test]
    public async Task AddInfrastructure_AppSettings_RegistersAllSources()
    {
        await using var provider = CreateProvider();

        var shops = await provider.GetRequiredService<IShopRepository>().GetAllAsync(CancellationToken.None);
        var statistics = await provider.GetRequiredService<StatisticsReport>().GetAsync(CancellationToken.None);

        await Assert.That(shops).IsEquivalentTo([
            new Shop("Computer Lounge", ShopKind.Shopify, new Uri("https://www.computerlounge.co.nz/"), "NZD"),
            new Shop("EliteHubs", ShopKind.Shopify, new Uri("https://elitehubs.com/"), "INR"),
            new Shop("Kryptronix", ShopKind.WooCommerce, new Uri("https://kryptronix.in/"), Currency: null)
        ]);
        await Assert.That(provider.GetServices<IShopConnector>().Select(connector => connector.Kind))
            .IsEquivalentTo(Enum.GetValues<ShopKind>());
        await Assert.That(statistics.Select(api => api.Name))
            .IsEquivalentTo(["Computer Lounge", "EliteHubs", "Kryptronix", "Frankfurter"]);
        await Assert.That(provider.GetRequiredService<IExchangeRateSource>().Name).IsEqualTo("Frankfurter");
    }

    [Test]
    public async Task AddInfrastructure_AppSettings_AreValidAndMatchTheDefaults()
    {
        await using var provider = CreateProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();

        await Assert.That(Read<CacheLifetimes>(provider)).IsEqualTo(new CacheLifetimes());
        await Assert.That(Read<CacheSizeSettings>(provider)).IsEqualTo(new CacheSizeSettings());
        await Assert.That(Read<HttpSettings>(provider)).IsEqualTo(new HttpSettings());
        await Assert.That(Read<StatisticsSettings>(provider)).IsEqualTo(new StatisticsSettings());
        await Assert.That(Read<AnomalySettings>(provider)).IsEqualTo(new AnomalySettings());
        await Assert.That(Read<ExchangeRateSettings>(provider)).IsEqualTo(new ExchangeRateSettings());
    }

    [Test]
    public async Task AddInfrastructure_AppSettings_StartsTheAnomalyCheckWithTheApplication()
    {
        await using var provider = CreateProvider();

        await Assert.That(provider.GetServices<IHostedService>().Count(service => service is AnomalyService)).IsEqualTo(1);
    }

    [Test]
    public async Task AddInfrastructure_ExchangeRateAddressGiven_IsUsed()
    {
        await using var provider = CreateProvider(("ExchangeRates:Address", "https://rates.test/"));

        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient("Frankfurter");

        await Assert.That(client.BaseAddress).IsEqualTo(new Uri("https://rates.test/"));
    }

    [Test]
    [Arguments("", "The Address field is required")]
    [Arguments("rates.test", "The Address field is not a valid fully-qualified http, https, or ftp URL")]
    [Arguments("htps://rates.test/", "The Address field is not a valid fully-qualified http, https, or ftp URL")]
    public async Task AddInfrastructure_InvalidExchangeRateAddress_FailsAtStartupNamingTheSetting(
        string address, string problem)
    {
        await using var provider = CreateProvider(("ExchangeRates:Address", address));
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate)
            .Throws<OptionsValidationException>().WithMessageContaining(problem);
    }

    private static T Read<T>(IServiceProvider provider)
        where T : class => provider.GetRequiredService<IOptions<T>>().Value;

    /// <summary>Registers everything, and checks that nothing it needs is missing.</summary>
    private static ServiceProvider CreateProvider(params (string Setting, string Value)[] replaced)
    {
        var configuration = TestSettings.Read(
        [
            ("Auth:Username", "demo"),
            ("Auth:Password", "demo"),
            ("Auth:SigningKey", "0123456789abcdef0123456789abcdef"),
            .. replaced
        ]);

        return new ServiceCollection()
            .AddSingleton(configuration)
            .AddLogging()
            .AddApplication()
            .AddInfrastructure(configuration)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
