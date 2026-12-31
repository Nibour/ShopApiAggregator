using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Shops;
using ShopApiAggregator.Infrastructure.Shops.Shopify;
using ShopApiAggregator.Infrastructure.Shops.WooCommerce;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

public class ShopRegistrationTests
{
    private static readonly (string Setting, string Value)[] ValidSettings =
    [
        ("Shops:0:Name", "First"),
        ("Shops:0:Kind", "Shopify"),
        ("Shops:0:Address", "https://first.test/"),
        ("Shops:0:Currency", "NZD"),
        ("Shops:1:Name", "Second"),
        ("Shops:1:Kind", "Shopify"),
        ("Shops:1:Address", "https://second.test/"),
        ("Shops:1:Currency", "INR"),
        ("Shops:2:Name", "Third"),
        ("Shops:2:Kind", "WooCommerce"),
        ("Shops:2:Address", "https://third.test/")
    ];

    [Test]
    public async Task AddShops_SecondShopifyShopInSettings_RegistersBoth()
    {
        await using var provider = CreateProvider(ValidSettings);

        var connectors = provider.GetServices<IShopConnector>().ToList();

        await Assert.That(connectors.Select(connector => connector.Shop)).IsEquivalentTo([
            new Shop("First", new Uri("https://first.test/")),
            new Shop("Second", new Uri("https://second.test/")),
            new Shop("Third", new Uri("https://third.test/"))
        ]);
        await Assert.That(connectors.Count(connector => connector is ShopifyConnector)).IsEqualTo(2);
        await Assert.That(connectors.Count(connector => connector is WooCommerceConnector)).IsEqualTo(1);
    }

    [Test]
    public async Task AddShops_ValidSettings_GivesEachShopItsOwnClient()
    {
        await using var provider = CreateProvider(ValidSettings);

        using var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient("Second");

        await Assert.That(client.BaseAddress).IsEqualTo(new Uri("https://second.test/"));
    }

    [Test]
    [Arguments("Shops:1:Name", "", "Shops:1", "Name")]
    [Arguments("Shops:1:Kind", "", "Second", "Kind")]
    [Arguments("Shops:1:Kind", "Magento", "Shops:1", "Kind")]
    [Arguments("Shops:1:Address", "", "Second", "Address")]
    [Arguments("Shops:1:Address", "https://", "Shops:1", "Address")]
    [Arguments("Shops:1:Address", "second.test", "Second", "Address")]
    [Arguments("Shops:1:Address", "htps://second.test/", "Second", "Address")]
    [Arguments("Shops:1:Currency", "", "Second", "Currency")]
    [Arguments("Shops:1:Currency", "Rupees", "Second", "Currency")]
    [Arguments("Shops:1:Name", "FIRST", "FIRST", "Name")]
    [Arguments("Shops:1:Name", "frankfurter", "frankfurter", "Name")]
    public async Task AddShops_InvalidSettings_ThrowsNamingTheProblem(
        string setting, string value, string expectedShop, string expectedSetting)
    {
        var settings = ValidSettings.Select(item => item.Setting == setting ? (setting, value) : item).ToArray();

        await Assert.That(() => CreateProvider(settings))
            .Throws<InvalidOperationException>()
            .WithMessageContaining(expectedShop)
            .And.WithMessageContaining(expectedSetting);
    }

    [Test]
    public async Task AddShops_NoShops_Throws()
    {
        await Assert.That(() => CreateProvider())
            .Throws<InvalidOperationException>().WithMessageContaining("Shops");
    }

    private static ServiceProvider CreateProvider(params (string Setting, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(item => KeyValuePair.Create(item.Setting, (string?)item.Value)))
            .Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddLogging()
            .AddApplication()
            .AddSourceHttp()
            .AddRequestStatistics()
            .AddShops(configuration)
            .BuildServiceProvider();
    }
}
