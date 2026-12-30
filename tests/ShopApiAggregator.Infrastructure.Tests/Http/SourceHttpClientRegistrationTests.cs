using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Infrastructure.Http;

namespace ShopApiAggregator.Infrastructure.Tests.Http;

public class SourceHttpClientRegistrationTests
{
    [Test]
    public async Task AddSourceHttp_NoSettings_UsesDefaults()
    {
        await using var provider = TestServices.Create().AddSourceHttp().BuildServiceProvider();

        await Assert.That(provider.GetRequiredService<IOptions<HttpSettings>>().Value).IsEqualTo(new HttpSettings
        {
            AttemptTimeout = TimeSpan.FromSeconds(5),
            TotalTimeout = TimeSpan.FromSeconds(12),
            RetryDelay = TimeSpan.FromMilliseconds(500),
            RequestsPerMinute = 30,
            DefaultPause = TimeSpan.FromMinutes(1),
            MaxPause = TimeSpan.FromHours(1)
        });
    }

    [Test]
    public async Task AddSourceHttp_SettingsGiven_UsesThem()
    {
        await using var provider = TestServices
            .Create(("Http:RequestsPerMinute", "10"), ("Http:AttemptTimeout", "00:00:02"))
            .AddSourceHttp()
            .BuildServiceProvider();

        var settings = provider.GetRequiredService<IOptions<HttpSettings>>().Value;

        await Assert.That(settings.RequestsPerMinute).IsEqualTo(10);
        await Assert.That(settings.AttemptTimeout).IsEqualTo(TimeSpan.FromSeconds(2));
    }

    [Test]
    [Arguments("Http:AttemptTimeout", "00:00:00", "Http:AttemptTimeout must be between")]
    [Arguments("Http:AttemptTimeout", "00:00:13", "Http:AttemptTimeout must not be longer than Http:TotalTimeout")]
    [Arguments("Http:AttemptTimeout", "00:00:00.005", "Http:AttemptTimeout must be between")]
    [Arguments("Http:TotalTimeout", "00:00:00", "Http:TotalTimeout must be between")]
    [Arguments("Http:TotalTimeout", "20", "Http:TotalTimeout must be between")]
    [Arguments("Http:RetryDelay", "-00:00:01", "RetryDelay must be above zero")]
    [Arguments("Http:RetryDelay", "00:00:13", "Http:RetryDelay must not be longer than Http:TotalTimeout")]
    [Arguments("Http:RequestsPerMinute", "0", "RequestsPerMinute must be above zero")]
    [Arguments("Http:DefaultPause", "00:00:00", "DefaultPause must be above zero")]
    [Arguments("Http:MaxPause", "00:00:00", "MaxPause must be above zero")]
    public async Task AddSourceHttp_InvalidSetting_FailsAtStartupNamingTheSetting(
        string setting, string value, string problem)
    {
        await using var provider = TestServices.Create((setting, value)).AddSourceHttp().BuildServiceProvider();
        var startupCheck = provider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate).Throws<OptionsValidationException>().WithMessageContaining(problem);
    }
}
