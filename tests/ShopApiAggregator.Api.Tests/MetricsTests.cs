using System.Diagnostics.Metrics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using ShopApiAggregator.Api.Telemetry;
using ShopApiAggregator.Infrastructure.Sources;

namespace ShopApiAggregator.Api.Tests;

public class MetricsTests
{
    /// <summary>An address on this computer where nothing listens.</summary>
    private const string UnusedEndpoint = "http://127.0.0.1:9";

    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task AddMetricsExport_NoEndpoint_RegistersNoMeterProvider(string? endpoint)
    {
        await using var provider = CreateServices(endpoint).BuildServiceProvider();

        await Assert.That(provider.GetService<MeterProvider>()).IsNull();
    }

    [Test]
    public async Task AddMetricsExport_EndpointSet_RegistersMeterProvider()
    {
        await using var provider = CreateServices(UnusedEndpoint).BuildServiceProvider();

        await Assert.That(provider.GetService<MeterProvider>()).IsNotNull();
    }

    [Test]
    [Arguments("localhost:4317")]
    [Arguments("collector")]
    public async Task AddMetricsExport_IncompleteEndpoint_Throws(string endpoint)
    {
        await Assert.That(() => { CreateServices(endpoint); })
            .Throws<InvalidOperationException>().WithMessageContaining("OTEL_EXPORTER_OTLP_ENDPOINT");
    }

    [Test]
    public async Task AddMetricsExport_EndpointSet_ExportsOnlyTheChosenMeters()
    {
        var exporter = new RecordingExporter();
        await using var provider = CreateServices(UnusedEndpoint)
            .ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddReader(new BaseExportingMetricReader(exporter)))
            .BuildServiceProvider();
        var meterProvider = provider.GetRequiredService<MeterProvider>();
        var meters = provider.GetRequiredService<IMeterFactory>();
        string[] chosen = ["System.Net.Http", "Microsoft.AspNetCore.Hosting", SourceMetrics.MeterName];
        foreach (var meter in chosen.Append("Other"))
        {
            meters.Create(meter).CreateCounter<long>("metrics_tests.count").Add(1);
        }

        meterProvider.ForceFlush(timeoutMilliseconds: 5000);

        await Assert.That(exporter.MeterNames).IsEquivalentTo(chosen);
        await Assert.That(exporter.Resource["service.name"]).IsEqualTo("ShopApiAggregator.Api");
        await Assert.That(exporter.Resource["service.version"]?.ToString()).StartsWith("1.0.0");
    }

    [Test]
    public async Task Search_Always_CountsSourceResults()
    {
        await using var factory = new ApiFactory();
        factory.ExternalApis.Fail(FakeExternalApis.EliteHubs);
        var client = await factory.CreateLoggedInClientAsync();
        using var results = new MetricCollector<long>(
            factory.Services.GetRequiredService<IMeterFactory>(),
            SourceMetrics.MeterName,
            "nibour.offers.source_results");

        await client.GetJsonAsync("/api/v1/offers?search=rtx");

        await Assert.That(results.GetMeasurementSnapshot().Select(result =>
            $"{result.Tags["nibour.source.name"]}: {result.Tags["nibour.source.result"]}")).IsEquivalentTo(
            ["Computer Lounge: fetched", "EliteHubs: unavailable", "Kryptronix: fetched", "Frankfurter: fetched"]);
    }

    [Test]
    public async Task Start_EndpointSet_ExportsMetrics()
    {
        await using var factory = new ApiFactory
        {
            Settings = new Dictionary<string, string> { ["OTEL_EXPORTER_OTLP_ENDPOINT"] = UnusedEndpoint }
        };

        await Assert.That(factory.Services.GetService<MeterProvider>()).IsNotNull();
    }

    private static IServiceCollection CreateServices(string? endpoint)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("OTEL_EXPORTER_OTLP_ENDPOINT", endpoint)])
            .Build();

        return new ServiceCollection()
            .AddMetrics()
            .AddSingleton<IConfiguration>(configuration)
            .AddMetricsExport(configuration);
    }

    /// <summary>Remembers which meters were exported, and for which application.</summary>
    private sealed class RecordingExporter : BaseExporter<Metric>
    {
        public HashSet<string> MeterNames { get; } = [];

        public Dictionary<string, object> Resource { get; } = [];

        public override ExportResult Export(in Batch<Metric> batch)
        {
            foreach (var metric in batch)
            {
                MeterNames.Add(metric.MeterName);
            }

            foreach (var (name, value) in ParentProvider.GetResource().Attributes)
            {
                Resource[name] = value;
            }

            return ExportResult.Success;
        }
    }
}
