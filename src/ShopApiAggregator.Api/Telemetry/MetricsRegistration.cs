using System.Reflection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using ShopApiAggregator.Infrastructure.Sources;

namespace ShopApiAggregator.Api.Telemetry;

/// <summary>Registers the export of metrics.</summary>
internal static class MetricsRegistration
{
    /// <summary>Sends metrics to an OpenTelemetry collector.</summary>
    /// <param name="services">The services to add to.</param>
    /// <returns>The same services.</returns>
    /// <remarks>
    /// The exporter reads all standard <c>OTEL_</c> settings itself. Metrics go to <c>http://localhost:4317</c>, unless
    /// <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> names another address.
    /// </remarks>
    public static IServiceCollection AddMetricsExport(this IServiceCollection services)
    {
        var assembly = typeof(MetricsRegistration).Assembly;
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                assembly.GetName().Name ?? nameof(ShopApiAggregator), serviceVersion: version))
            .WithMetrics(metrics => metrics
                .AddMeter("System.Net.Http", "Microsoft.AspNetCore.Hosting", SourceMetrics.MeterName)
                .AddOtlpExporter());

        return services;
    }
}
