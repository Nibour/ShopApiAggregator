using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace ShopApiAggregator.Api.Tests;

/// <summary>Runs the whole application with its real settings and fake external APIs.</summary>
internal sealed class ApiFactory : WebApplicationFactory<Program>
{
    public FakeExternalApis ExternalApis { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Http:RetryDelay", "00:00:00.001");
        builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(
            client => client.ConfigurePrimaryHttpMessageHandler(() => ExternalApis)));
    }
}
