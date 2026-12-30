using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Statistics;
using ShopApiAggregator.Domain.Statistics;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure.Tests.Statistics;

public class StatisticsRegistrationTests
{
    [Test]
    public async Task AddRequestStatistics_NoSettings_UsesDefaults()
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
    public async Task AddRequestStatistics_SourcesRegistered_ListsThemAll()
    {
        await using var provider = CreateProvider();

        var statistics = provider.GetRequiredService<IStatisticsStore>().Read();

        await Assert.That(statistics.Select(api => api.Name)).IsEquivalentTo(["First", "Second"]);
    }

    [Test]
    public async Task AddRequestStatistics_LimitsInSettings_AreUsedForTheBuckets()
    {
        await using var provider = CreateProvider(("Statistics:FastBelowMs", "500"), ("Statistics:SlowAboveMs", "900"));
        var store = provider.GetRequiredService<IStatisticsStore>();

        store.Record("First", TimeSpan.FromMilliseconds(400), failed: false);

        var fast = store.Read().Single(api => api.Name == "First").Buckets
            .Single(bucket => bucket.Bucket == PerformanceBucket.Fast);
        await Assert.That(fast.Requests).IsEqualTo(1);
    }

    [Test]
    [Arguments("Statistics:FastBelowMs", "0", "FastBelowMs must be above zero")]
    [Arguments("Statistics:FastBelowMs", "201", "Statistics:FastBelowMs must not be above Statistics:SlowAboveMs")]
    [Arguments("Anomalies:Interval", "00:00:00", "Interval must be above zero")]
    [Arguments("Anomalies:Window", "-00:01:00", "Window must be above zero")]
    [Arguments("Anomalies:PercentAbove", "0", "PercentAbove must be above zero")]
    [Arguments("Anomalies:MinimumRequests", "0", "MinimumRequests must be above zero")]
    public async Task AddRequestStatistics_InvalidSetting_FailsAtStartupNamingTheSetting(
        string setting, string value, string problem)
    {
        await using var provider = CreateProvider((setting, value));
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate).Throws<OptionsValidationException>().WithMessageContaining(problem);
    }

    private static ServiceProvider CreateProvider(params (string Setting, string Value)[] settings)
    {
        var services = TestServices.Create(settings).AddRequestStatistics().AddSourceHttp();
        services.AddSourceHttpClient("First", new Uri("https://first.test/"));
        services.AddSourceHttpClient("Second", new Uri("https://second.test/"));

        return services.BuildServiceProvider();
    }
}
