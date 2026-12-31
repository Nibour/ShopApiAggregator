using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Shops;

namespace ShopApiAggregator.Infrastructure.Tests.Shops;

public class ShopRegistrationTests
{
    private static readonly (string Setting, string Value)[] ValidSettings =
    [
        ("ShopCatalog:Shops:0:Name", "First"),
        ("ShopCatalog:Shops:0:Kind", "Shopify"),
        ("ShopCatalog:Shops:0:Address", "https://first.test/"),
        ("ShopCatalog:Shops:0:Currency", "NZD"),
        ("ShopCatalog:Shops:1:Name", "Second"),
        ("ShopCatalog:Shops:1:Kind", "WooCommerce"),
        ("ShopCatalog:Shops:1:Address", "https://second.test/")
    ];

    [Test]
    public async Task AddShops_ShopsInSettings_AreAllAvailable()
    {
        await using var provider = CreateProvider(ValidSettings);

        var shops = await provider.GetRequiredService<IShopRepository>().GetAllAsync(CancellationToken.None);

        await Assert.That(shops).IsEquivalentTo([
            new Shop("First", ShopKind.Shopify, new Uri("https://first.test/"), "NZD"),
            new Shop("Second", ShopKind.WooCommerce, new Uri("https://second.test/"), Currency: null)
        ]);
    }

    /// <summary>
    /// Changes one setting of the second shop, or removes it if the value is <see langword="null"/>. The message may be
    /// that of an inner exception, because .NET names the setting only there.
    /// </summary>
    [Test]
    [Arguments("Name", null, "parameter 'Name' has no matching config")]
    [Arguments("Kind", null, "parameter 'Kind' has no matching config")]
    [Arguments("Address", null, "parameter 'Address' has no matching config")]
    [Arguments("Kind", "Magento", "'ShopCatalog:Shops:1:Kind'")]
    [Arguments("Address", "https://", "'ShopCatalog:Shops:1:Address'")]
    [Arguments("Adress", "https://second.test/", "'Adress'")]
    [Arguments("Curency", "INR", "'Curency'")]
    [Arguments("Name", "", "The Name field is required")]
    [Arguments("Address", "second.test", "The Address field is not a valid")]
    [Arguments("Address", "htps://second.test/", "The Address field is not a valid")]
    [Arguments("Currency", "", "The field Currency must be a string with a minimum length of 3")]
    [Arguments("Currency", "Rupees", "The field Currency must be a string with a minimum length of 3")]
    public async Task AddShops_WrongShop_StopsTheStartNamingTheSetting(string setting, string? value, string message)
    {
        var changed = $"ShopCatalog:Shops:1:{setting}";
        var settings = ValidSettings.Where(item => item.Setting != changed);
        await using var provider = CreateProvider(value is null ? settings : settings.Append((changed, value)));
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        var exception = await Assert.That(startupCheck.Validate).Throws<Exception>();

        await Assert.That(exception?.ToString()).Contains(message);
    }

    [Test]
    public async Task AddShops_NoShops_StopsTheStart()
    {
        await using var provider = CreateProvider([]);
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate)
            .Throws<OptionsValidationException>().WithMessageContaining("The field Shops must be");
    }

    private static ServiceProvider CreateProvider(IEnumerable<(string Setting, string Value)> settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Http:Resilience:Retry:MaxRetryAttempts", "1")])
            .AddInMemoryCollection(settings.Select(item => KeyValuePair.Create(item.Setting, (string?)item.Value)))
            .Build();

        return new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddShops(configuration)
            .BuildServiceProvider();
    }
}
