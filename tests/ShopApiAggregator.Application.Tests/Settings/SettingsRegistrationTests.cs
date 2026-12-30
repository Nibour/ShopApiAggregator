using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Settings;

namespace ShopApiAggregator.Application.Tests.Settings;

public class SettingsRegistrationTests
{
    [Test]
    public async Task AddSettings_SettingGiven_ReadsItFromTheSection()
    {
        await using var provider = CreateProvider(("Sample:Count", "7"), ("Count", "8"), ("Other:Count", "9"));

        await Assert.That(provider.GetRequiredService<IOptions<SampleSettings>>().Value.Count).IsEqualTo(7);
    }

    [Test]
    public async Task AddSettings_SectionMissing_KeepsTheDefaults()
    {
        await using var provider = CreateProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();

        await Assert.That(provider.GetRequiredService<IOptions<SampleSettings>>().Value.Count).IsEqualTo(5);
    }

    [Test]
    [Arguments("0", "Count must be above zero")]
    [Arguments("11", "Count must not be above ten")]
    public async Task AddSettings_AttributeOrAddedRuleBroken_FailsAtStartup(string count, string problem)
    {
        await using var provider = CreateProvider(("Sample:Count", count));
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate).Throws<OptionsValidationException>().WithMessageContaining(problem);
    }

    private static ServiceProvider CreateProvider(params (string Setting, string Value)[] settings)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(item => KeyValuePair.Create(item.Setting, (string?)item.Value)))
            .Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration);
        services.AddSettings<SampleSettings>().Validate(sample => sample.Count <= 10, "Count must not be above ten.");

        return services.BuildServiceProvider();
    }

    private sealed record SampleSettings : ISettings
    {
        public static string SectionName => "Sample";

        [Positive]
        public int Count { get; init; } = 5;
    }
}
