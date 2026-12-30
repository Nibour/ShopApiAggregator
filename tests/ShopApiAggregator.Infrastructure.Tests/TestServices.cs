using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ShopApiAggregator.Infrastructure.Tests;

internal static class TestServices
{
    /// <summary>Creates services that read the given settings.</summary>
    public static IServiceCollection Create(params (string Setting, string Value)[] settings) =>
        new ServiceCollection().AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(item => KeyValuePair.Create(item.Setting, (string?)item.Value)))
            .Build());
}
