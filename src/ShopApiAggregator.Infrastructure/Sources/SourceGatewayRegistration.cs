using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Registers the gateway to the sources.</summary>
internal static class SourceGatewayRegistration
{
    /// <summary>Adds the gateway with its decorators.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    /// <remarks>
    /// Each decorator goes around the ones before it, so a call passes them from the last to the first. The fallback is
    /// outermost, because the others need to see a failure as an exception.
    /// </remarks>
    public static IServiceCollection AddSourceGateway(this IServiceCollection services)
    {
        services.AddSettings<CacheSizeSettings>();
        services.AddOptions<MemoryCacheOptions>().Configure<IOptions<CacheSizeSettings>>(
            (memory, settings) => memory.SizeLimit = settings.Value.SizeLimitBytes);

        services.TryAddSingleton(TimeProvider.System);
        services.AddMetrics();
        services.AddHybridCache();
        services.AddSingleton<SourceMetrics>();

        services.AddSingleton<ISourceGateway, SourceGateway>();
        services.Decorate<ISourceGateway, PausingSourceGateway>();
        services.Decorate<ISourceGateway, CachedSourceGateway>();
        services.Decorate<ISourceGateway, MetricsSavingGateway>();
        services.Decorate<ISourceGateway, FallbackSourceGateway>();

        return services;
    }
}
