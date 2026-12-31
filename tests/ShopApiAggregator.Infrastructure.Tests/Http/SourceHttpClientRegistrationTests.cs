using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

public class SourceHttpClientRegistrationTests
{
    [Test]
    public async Task AddSourceHttp_AppSettings_AreUsed()
    {
        await using var provider = CreateProvider();

        await Assert.That(provider.GetRequiredService<IOptions<HttpSettings>>().Value).IsEqualTo(new HttpSettings
        {
            RequestsPerMinute = 30,
            DefaultPause = TimeSpan.FromMinutes(1),
            MaxPause = TimeSpan.FromHours(1)
        });
    }

    [Test]
    public async Task AddSourceHttp_SettingsReplaced_UsesThem()
    {
        await using var provider = CreateProvider(("Http:RequestsPerMinute", "10"), ("Http:MaxPause", "00:30:00"));

        var settings = provider.GetRequiredService<IOptions<HttpSettings>>().Value;

        await Assert.That(settings.RequestsPerMinute).IsEqualTo(10);
        await Assert.That(settings.MaxPause).IsEqualTo(TimeSpan.FromMinutes(30));
    }

    [Test]
    [Arguments("Http:RequestsPerMinute", "0", "RequestsPerMinute must be above zero")]
    [Arguments("Http:DefaultPause", "00:00:00", "DefaultPause must be above zero")]
    [Arguments("Http:MaxPause", "00:00:00", "MaxPause must be above zero")]
    [Arguments("Http:Resilience:AttemptTimeout:Timeout", "00:00:13", "Attempt Timeout: 13s")]
    [Arguments("Http:Resilience:TotalRequestTimeout:Timeout", "20", "TotalRequestTimeout")]
    public async Task AddSourceHttp_InvalidSetting_FailsAtStartupNamingTheSetting(
        string setting, string value, string problem)
    {
        await using var provider = CreateProvider((setting, value));
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate).Throws<OptionsValidationException>().WithMessageContaining(problem);
    }

    private static ServiceProvider CreateProvider(params (string Setting, string Value)[] replaced)
    {
        var configuration = TestSettings.Read(replaced);

        return new ServiceCollection()
            .AddSingleton(configuration)
            .AddSourceHttp()
            .AddHttpClient("Shop")
            .AddSourceHandlers(configuration)
            .Services.BuildServiceProvider();
    }
}
