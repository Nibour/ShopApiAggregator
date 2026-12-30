using System.Reflection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using ShopApiAggregator.Application.Settings;
using ShopApiAggregator.Infrastructure.Sources;

namespace ShopApiAggregator.Api.Telemetry;

/// <summary>Registers the export of metrics.</summary>
internal static class MetricsRegistration
{
    /// <summary>The setting with the address of the collector. The name is the standard one of OpenTelemetry.</summary>
    private const string EndpointSetting = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>Sends metrics to an OpenTelemetry collector, if one is configured.</summary>
    /// <param name="services">The services to add to.</param>
    /// <param name="configuration">The settings, from which the address is read.</param>
    /// <returns>The same services.</returns>
    /// <exception cref="InvalidOperationException">The address isn't complete.</exception>
    /// <remarks>
    /// The exporter reads the address and its other settings itself, so all standard <c>OTEL_</c> settings work.
    /// </remarks>
    public static IServiceCollection AddMetricsExport(this IServiceCollection services, IConfiguration configuration)
    {
        var endpoint = configuration[EndpointSetting];

        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return services;
        }

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address) || !WebAddressAttribute.IsWebAddress(address))
        {
            throw new InvalidOperationException(
                $"{EndpointSetting} must be a complete web address, such as http://localhost:4317.");
        }

        services.AddOpenTelemetry()
            .ConfigureResource(DescribeApplication)
            .WithMetrics(metrics => metrics
                .AddMeter("System.Net.Http", "Microsoft.AspNetCore.Hosting", SourceMetrics.MeterName)
                .AddOtlpExporter());

        return services;
    }

    /// <summary>Adds the name and version of the application to all metrics.</summary>
    /// <param name="resource">Describes the application.</param>
    private static void DescribeApplication(ResourceBuilder resource)
    {
        var assembly = typeof(MetricsRegistration).Assembly;

        resource.AddService(
            assembly.GetName().Name ?? nameof(ShopApiAggregator),
            serviceVersion: assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);
    }
}
