using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ShopApiAggregator.Application;
using ShopApiAggregator.Infrastructure.Currencies;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Shops;
using ShopApiAggregator.Infrastructure.Sources;
using ShopApiAggregator.Infrastructure.Statistics;

namespace ShopApiAggregator.Infrastructure;

/// <summary>Registers everything that talks to the external APIs.</summary>
public static class InfrastructureRegistration
{
    /// <summary>Adds the shops, the exchange rates, and what they share: HTTP, cache, statistics and the check for slow APIs.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The settings, from which the shops, the timeouts and the retry are read.</param>
    /// <returns>The same services.</returns>
    /// <exception cref="InvalidOperationException">The settings of the shops are wrong.</exception>
    /// <remarks>It needs the services from <see cref="ApplicationRegistration.AddApplication"/>.</remarks>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration) =>
        services
            .AddSourceHttp()
            .AddSourceGateway()
            .AddRequestStatistics()
            .AddShops(configuration)
            .AddExchangeRates(configuration);
}
