using System.Diagnostics.Metrics;
using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Polly.RateLimiting;
using Refit;
using ShopApiAggregator.Application.Sources;
using ShopApiAggregator.Domain.Currencies;
using ShopApiAggregator.Domain.Offers;
using ShopApiAggregator.Infrastructure.Http;
using ShopApiAggregator.Infrastructure.Sources;

namespace ShopApiAggregator.Infrastructure.Tests.Sources;

public class SourceGatewayTests : IAsyncDisposable
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero));
    private readonly ServiceProvider provider;
    private readonly ISourceGateway gateway;
    private readonly MetricCollector<long> results;
    private int fetches;

    public SourceGatewayTests()
    {
        provider = CreateProvider();
        gateway = provider.GetRequiredService<ISourceGateway>();
        results = new MetricCollector<long>(
            provider.GetRequiredService<IMeterFactory>(), SourceMetrics.MeterName, "nibour.offers.source_results");
    }

    public async ValueTask DisposeAsync()
    {
        results.Dispose();
        await provider.DisposeAsync();
    }

    [Test]
    public async Task GetAsync_SecondCall_UsesCache()
    {
        var first = await GetAsync("key", "value");
        var second = await GetAsync("key", "other value");

        await Assert.That(first).IsEqualTo("value");
        await Assert.That(second).IsEqualTo("value");
        await Assert.That(fetches).IsEqualTo(1);
        await AssertResultsAsync("fetched", "cached");
    }

    [Test]
    public async Task GetAsync_OtherSourceOrKey_IsFetchedSeparately()
    {
        await GetAsync("key", "value");

        await Assert.That(await GetAsync("other key", "second")).IsEqualTo("second");
        await Assert.That(await GetAsync("key", "third", source: "Other")).IsEqualTo("third");
    }

    [Test]
    public async Task GetAsync_Lifetime_IsPassedToTheCache()
    {
        var cache = new PassThroughCache();

        await new CachedSourceGateway(new SourceGateway(), cache)
            .GetAsync("Shop", "key", Lifetime, _ => Task.FromResult("value"), CancellationToken.None);

        await Assert.That(cache.Options?.Expiration).IsEqualTo(Lifetime);
        await Assert.That(cache.Options?.LocalCacheExpiration).IsEqualTo(Lifetime);
    }

    [Test]
    public async Task GetAsync_RealData_IsCached()
    {
        IReadOnlyList<Offer> offers =
            [new("Shop", "RTX 5070", "Graphic Card", 107618m, "INR", true, new Uri("https://shop.test/rtx"))];
        IReadOnlyList<Currency> currencies = [new("NZD", "New Zealand Dollar")];
        var rates = new ExchangeRates(new Dictionary<string, decimal> { ["EUR"] = 1m, ["INR"] = 99.73m });

        await Assert.That(await GetTwiceAsync("offers", offers)).IsEquivalentTo(offers);
        await Assert.That(await GetTwiceAsync("currencies", currencies)).IsEquivalentTo(currencies);
        await Assert.That((await GetTwiceAsync("rates", rates))?.Rates).IsEquivalentTo(rates.Rates);
        await Assert.That(fetches).IsEqualTo(3);
    }

    [Test]
    public async Task GetAsync_SameKeyAtOnce_FetchesOnce()
    {
        var answer = new TaskCompletionSource<string>();

        var calls = Enumerable.Range(0, 20).Select(_ => GetAsync("key", _ => answer.Task)).ToList();
        answer.SetResult("value");
        var values = await Task.WhenAll(calls);

        await Assert.That(values.All(value => value == "value")).IsTrue();
        await Assert.That(fetches).IsEqualTo(1);
        await AssertResultsAsync(["fetched", .. Enumerable.Repeat("cached", 19)]);
    }

    [Test]
    public async Task GetAsync_FetchFails_ReturnsNullAndPauses()
    {
        var failed = await FailAsync("key");
        var paused = await GetAsync("other key", "value");

        await Assert.That(failed).IsNull();
        await Assert.That(paused).IsNull();
        await Assert.That(fetches).IsEqualTo(1);
        await AssertResultsAsync("unavailable", "unavailable");
        var warning = Logs.Single(log => log.Level >= LogLevel.Warning);
        await Assert.That(warning.Message).Contains("Shop");
        await Assert.That(warning.Message).Contains("00:01:00");
    }

    [Test]
    public async Task GetAsync_SharedFetchFails_PausesOnce()
    {
        var answer = new TaskCompletionSource<string>();

        var calls = Enumerable.Range(0, 5).Select(_ => GetAsync("key", _ => answer.Task)).ToList();
        answer.SetException(new HttpRequestException("No connection"));
        var values = await Task.WhenAll(calls);

        await Assert.That(values.All(value => value is null)).IsTrue();
        await Assert.That(Logs.Count(log => log.Level >= LogLevel.Warning)).IsEqualTo(1);
    }

    [Test]
    public async Task GetAsync_OneSourceFails_OthersStillWork()
    {
        await FailAsync("key");

        await Assert.That(await GetAsync("key", "value", source: "Other")).IsEqualTo("value");
    }

    [Test]
    public async Task GetAsync_PausedButCached_ReturnsCachedValue()
    {
        await GetAsync("cached key", "value");
        await FailAsync("other key");

        await Assert.That(await GetAsync("cached key", "new value")).IsEqualTo("value");
    }

    [Test]
    public async Task GetAsync_FailureThenPauseEnds_FetchesAgain()
    {
        await FailAsync("key");

        clock.Advance(TimeSpan.FromMinutes(1));

        await Assert.That(await GetAsync("key", "value")).IsEqualTo("value");
    }

    [Test]
    public async Task GetAsync_TooManyRequests_PausesForRetryAfter()
    {
        var answer = await CallApiAsync(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests)
        {
            Headers = { { "Retry-After", "300" } }
        });

        await Assert.That(answer).IsNull();
        clock.Advance(TimeSpan.FromSeconds(299));
        await Assert.That(await GetAsync("key", "value")).IsNull();
        clock.Advance(TimeSpan.FromSeconds(1));
        await Assert.That(await GetAsync("key", "value")).IsEqualTo("value");
    }

    [Test]
    public async Task GetAsync_HtmlInsteadOfJson_ReturnsNullAndPauses()
    {
        var answer = await CallApiAsync(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("<html>Back soon</html>", Encoding.UTF8, "text/html")
        });

        await Assert.That(answer).IsNull();
        await Assert.That(await GetAsync("key", "value")).IsNull();
    }

    [Test]
    public async Task GetAsync_LimitReached_ReturnsNullWithoutPause()
    {
        var answer = await CallApiAsync(_ => throw new RateLimiterRejectedException());

        await Assert.That(answer).IsNull();
        await Assert.That(await GetAsync("key", "value")).IsEqualTo("value");
        await AssertResultsAsync("unavailable", "fetched");
        await Assert.That(Logs.Any(log => log.Level >= LogLevel.Warning)).IsFalse();
    }

    [Test]
    public async Task GetAsync_OneOfTwoCallersLeaves_OtherStillGetsResult()
    {
        var answer = new TaskCompletionSource<string>();
        using var leaving = new CancellationTokenSource();
        var first = GetAsync("key", token => answer.Task.WaitAsync(token), leaving.Token);
        var second = GetAsync("key", token => answer.Task.WaitAsync(token));

        await leaving.CancelAsync();
        await Assert.That(() => first).Throws<OperationCanceledException>();
        answer.SetResult("value");

        await Assert.That(await second).IsEqualTo("value");
        await Assert.That(fetches).IsEqualTo(1);
        await AssertResultsAsync("fetched", "cached");
        await Assert.That(await GetAsync("other key", "not paused")).IsEqualTo("not paused");
    }

    [Test]
    public async Task GetAsync_OnlyCallerLeaves_CancelsTheFetch()
    {
        var fetchCancelled = new TaskCompletionSource();
        using var leaving = new CancellationTokenSource();
        var call = GetAsync("key", WaitForCancellationAsync, leaving.Token);

        await leaving.CancelAsync();

        await Assert.That(() => call).Throws<OperationCanceledException>();
        await fetchCancelled.Task.WaitAsync(TestGuard.Limit);

        async Task<string> WaitForCancellationAsync(CancellationToken cancellationToken)
        {
            try
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);

                return "never";
            }
            finally
            {
                fetchCancelled.SetResult();
            }
        }
    }

    [Test]
    public async Task GetAsync_FetchCancelledByCaller_DoesNotPause()
    {
        var pausingGateway = new PausingSourceGateway(
            new SourceGateway(),
            provider.GetRequiredService<IOptions<HttpSettings>>(),
            clock,
            provider.GetRequiredService<ILogger<PausingSourceGateway>>());
        using var leaving = new CancellationTokenSource();
        var call = pausingGateway.GetAsync(
            "Shop", "key", Lifetime, token => new TaskCompletionSource<string>().Task.WaitAsync(token), leaving.Token);

        await leaving.CancelAsync();

        await Assert.That(() => call).Throws<OperationCanceledException>();
        await Assert.That(Logs.Any(log => log.Level >= LogLevel.Warning)).IsFalse();
        await Assert.That(await pausingGateway.GetAsync(
            "Shop", "key", Lifetime, _ => Task.FromResult("value"), CancellationToken.None)).IsEqualTo("value");
    }

    [Test]
    public async Task GetAsync_ManyKeys_StaysWithinSizeLimit()
    {
        await using var smallProvider = CreateProvider(("Cache:SizeLimitBytes", "20000"));
        var smallGateway = smallProvider.GetRequiredService<ISourceGateway>();

        for (var key = 0; key < 200; key++)
        {
            await smallGateway.GetAsync(
                "Shop", $"key {key}", Lifetime, _ => Task.FromResult(new string('a', 1_000)), CancellationToken.None);
        }

        var cache = (MemoryCache)smallProvider.GetRequiredService<IMemoryCache>();
        await Assert.That(cache.Count).IsBetween(1, 24);
    }

    [Test]
    public async Task AddSourceGateway_NoSettings_UsesDefaultSize()
    {
        await Assert.That(provider.GetRequiredService<IOptions<CacheSizeSettings>>().Value)
            .IsEqualTo(new CacheSizeSettings { SizeLimitBytes = 52_428_800 });
    }

    [Test]
    public async Task AddSourceGateway_SizeNotPositive_FailsAtStartupNamingTheSetting()
    {
        await using var invalidProvider = CreateProvider(("Cache:SizeLimitBytes", "0"));
        var startupCheck = invalidProvider.GetRequiredService<IStartupValidator>();

        await Assert.That(startupCheck.Validate)
            .Throws<OptionsValidationException>().WithMessageContaining("SizeLimitBytes must be above zero");
    }

    private IReadOnlyList<FakeLogRecord> Logs => provider.GetFakeLogCollector().GetSnapshot();

    private ServiceProvider CreateProvider(params (string Setting, string Value)[] settings) =>
        new ServiceCollection()
            .AddSingleton(TestSettings.Read(settings))
            .AddSingleton<TimeProvider>(clock)
            .AddLogging(logging => logging.AddFakeLogging())
            .AddSourceGateway()
            .BuildServiceProvider();

    private Task<string?> GetAsync(string key, string value, string source = "Shop") =>
        FetchAsync(source, key, _ => Task.FromResult(value), CancellationToken.None);

    private Task<string?> GetAsync(
        string key, Func<CancellationToken, Task<string>> fetch, CancellationToken cancellationToken = default) =>
        FetchAsync("Shop", key, fetch, cancellationToken);

    private Task<string?> FailAsync(string key) =>
        GetAsync(key, _ => throw new HttpRequestException("No connection"));

    private async Task<T?> GetTwiceAsync<T>(string key, T value)
        where T : class
    {
        await FetchAsync("Shop", key, _ => Task.FromResult(value), CancellationToken.None);

        return await FetchAsync("Shop", key, _ => Task.FromResult(value), CancellationToken.None);
    }

    /// <summary>Calls a real Refit client, whose HTTP answer is made up.</summary>
    private async Task<TestAnswer?> CallApiAsync(Func<HttpRequestMessage, HttpResponseMessage> answer)
    {
        using var http = new HttpClient(new FakeHttpHandler(answer)) { BaseAddress = new Uri("https://shop.test/") };
        var api = RestService.ForGenerated<ITestApi>(
            http, new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.CamelCase)));

        return await FetchAsync("Shop", "api", api.GetAsync, CancellationToken.None);
    }

    private Task<T?> FetchAsync<T>(
        string source, string key, Func<CancellationToken, Task<T>> fetch, CancellationToken cancellationToken)
        where T : class =>
        gateway.GetAsync(
            source,
            key,
            Lifetime,
            token =>
            {
                Interlocked.Increment(ref fetches);

                return fetch(token);
            },
            cancellationToken).WaitAsync(TestGuard.Limit, CancellationToken.None);

    private async Task AssertResultsAsync(params string[] expected)
    {
        var measurements = results.GetMeasurementSnapshot();

        await Assert.That(measurements.Select(result => result.Tags["nibour.source.result"])).IsEquivalentTo(expected);
        await Assert.That(measurements.All(result => (string?)result.Tags["nibour.source.name"] == "Shop")).IsTrue();
        await Assert.That(measurements.Sum(result => result.Value)).IsEqualTo(expected.Length);
    }
}
