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
    public async Task AddMetricsExport_EndpointSet_RegistersMeterProvider()
    {
        await using var provider = CreateServices(UnusedEndpoint).BuildServiceProvider();

        await Assert.That(provider.GetService<MeterProvider>()).IsNotNull();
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

        meterProvider.ForceFlush();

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

    /// <summary>Metrics that are sent over HTTP instead of gRPC use the HTTP clients of the application.</summary>
    [Test]
    public async Task Export_OverHttp_HasNoRequestLimit()
    {
        await using var factory = new ApiFactory
        {
            Settings = new Dictionary<string, string> { ["Http:RequestsPerMinute"] = "1" }
        };
        factory.ExternalApis.SendHtml("collector.test");
        using var client = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient("OtlpMetricExporter");

        using var first = await client.GetAsync(new Uri("https://collector.test/"));
        using var second = await client.GetAsync(new Uri("https://collector.test/"));

        await Assert.That(second.IsSuccessStatusCode).IsTrue();
    }

    private static IServiceCollection CreateServices(string endpoint)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new("OTEL_EXPORTER_OTLP_ENDPOINT", endpoint)])
            .Build();

        return new ServiceCollection()
            .AddMetrics()
            .AddSingleton<IConfiguration>(configuration)
            .AddMetricsExport();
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
