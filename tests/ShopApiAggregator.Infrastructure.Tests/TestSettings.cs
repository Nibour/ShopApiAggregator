using Microsoft.Extensions.Configuration;

namespace ShopApiAggregator.Infrastructure.Tests;

internal static class TestSettings
{
    /// <summary>Reads the <c>appsettings.json</c> of the Api project, with some of its settings replaced.</summary>
    public static IConfiguration Read(params (string Setting, string Value)[] replaced) =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"))
            .AddInMemoryCollection(replaced.Select(item => KeyValuePair.Create(item.Setting, (string?)item.Value)))
            .Build();
}
