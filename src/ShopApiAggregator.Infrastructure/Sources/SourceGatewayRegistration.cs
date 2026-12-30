using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using ShopApiAggregator.Application;
using ShopApiAggregator.Application.Sources;

namespace ShopApiAggregator.Infrastructure.Sources;

/// <summary>Registers the gateway to the sources.</summary>
internal static class SourceGatewayRegistration
{
    /// <summary>Adds the gateway with its cache, pause and metric.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    public static IServiceCollection AddSourceGateway(this IServiceCollection services)
    {
        services.AddOptions<CacheSizeSettings>()
            .BindConfiguration(CacheSizeSettings.SectionName)
            .ValidatePositive(
                $"{CacheSizeSettings.SectionName}:{nameof(CacheSizeSettings.SizeLimitBytes)}",
                cache => cache.SizeLimitBytes)
            .ValidateOnStart();
        services.AddOptions<MemoryCacheOptions>().Configure<IOptions<CacheSizeSettings>, TimeProvider>(ConfigureMemory);

        services.TryAddSingleton(TimeProvider.System);
        services.AddMetrics();
        services.AddHybridCache();
        services.AddSingleton<SourcePause>();
        services.AddSingleton<SourceMetrics>();
        services.AddSingleton<ISourceGateway, CachedSourceGateway>();

        return services;
    }

    /// <summary>Gives the memory behind the cache its size limit and clock.</summary>
    /// <param name="memory">The options of the memory cache.</param>
    /// <param name="settings">Contains the size limit.</param>
    /// <param name="time">The clock.</param>
    private static void ConfigureMemory(
        MemoryCacheOptions memory, IOptions<CacheSizeSettings> settings, TimeProvider time)
    {
        memory.SizeLimit = settings.Value.SizeLimitBytes;
        memory.Clock = new CacheClock(time);
    }
}
