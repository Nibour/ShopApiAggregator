# Shop Offers Aggregator Implementation Plan

> The code was reworked afterwards, so names and files here may be out of date. See the [plan of the rework](2026-12-31-code-rework.md).

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** An ASP.NET Core API that searches three hardware shops at once, converts prices to a chosen currency, and reports how the external APIs perform.

**Architecture:** Clean Architecture in four projects. Domain holds the rules, Application the use cases and the interfaces they need, Infrastructure the external APIs, cache, pause, limit and statistics, and Api the endpoints and login. Every external call goes through one gateway (cache, then pause) and one HTTP pipeline (retry, then limit, then statistics), so a new source gets all of it without extra code.

**Tech Stack:** .NET 10, Minimal APIs, Refit, HybridCache, Microsoft.Extensions.Http.Resilience, JWT bearer, OpenTelemetry metrics, TUnit, NSubstitute.

**Spec:** `docs/superpowers/specs/2026-12-30-shop-offers-aggregator-design.md`

## Global Constraints

- `CLAUDE.md` applies to all code. Most easily missed: no comments inside member bodies, XML docs on private and internal members too, no `null!`, logging only through `LoggerMessage`, records for data, `CancellationToken` on every async endpoint.
- **Settings use the options pattern.** One record per section with `init` properties and default values, a `SectionName` from the interface `ISettings`, our own `AddSettings<T>()`, which binds the section and checks it at startup, and `IOptions<T>` where they are used. Rules about one setting are attributes on its property: `[Required]`, `[Url]`, and our own `[Positive]` in `src/ShopApiAggregator.Application/Settings/`. Rules that compare settings, need more context or explain the format stay in the registration as `.Validate(…)`. Error messages name the setting. The list of shops is the one exception, explained in Task 7. Each task adds its own section to `src/ShopApiAggregator.Api/appsettings.json`, with the values listed in Task 8.
- **All log messages live in one file,** `src/ShopApiAggregator.Infrastructure/Logging/LogTemplates.cs`: a `private const string` for the text and a `LoggerMessage` extension method on `ILogger`. Code calls `logger.LogSourceFailed(…)`, so classes that log don't need to be `partial`. Each task adds the messages it uses.
- Tests: TUnit and NSubstitute, `MethodName_Condition_ExpectedResult`, Arrange / Act / Assert.
- **No automated test calls a real API or waits for real time.** Fake HTTP answers, and use `FakeTimeProvider`.
- **Never call a shop during development**, except the one approved check in Task 13.
- Warnings fail the build. Only .NET's default compiler and analyzer rules apply: no StyleCop, `.editorconfig` or `.globalconfig`. Follow the usual .NET conventions: 4-space indent, file-scoped namespaces, `using` lines at the top, one type per file.
- Latest stable packages only, no previews. Packages released with .NET stay on 10.x.
- Work directly on `main`. **Stop after every task without committing**, so the project owner can review the changes in the working tree. Commit only after they approve, then start the next task.
- Tick a task's boxes in this file in the same commit as its work.
- Commit only the files a task names. `.claude/` stays uncommitted. Commits are authored by Nibour only: no co-author line and no mention of Claude or AI in the message.
- Run this first in every shell, because the system `dotnet` has no .NET 10 SDK: `export DOTNET_ROOT=~/.dotnet PATH=~/.dotnet:$PATH`

### Library behaviour, checked on 2026-12-30

- Refit 18 has no `RestService.For`. Use `RestService.ForGenerated<T>(httpClient, jsonContext)` with a `JsonSerializerContext`; without one, reading JSON throws.
- Refit throws `ApiException` for error answers and unreadable JSON. `Headers.RetryAfter` is filled in. A fake `HttpMessageHandler` must set `response.RequestMessage = request`, or Refit throws `InvalidOperationException` instead.
- `HybridCache` follows a fake clock only if `MemoryCacheOptions.Clock` is set to an `ISystemClock` that reads the `TimeProvider`.
- `HybridCache` returns the same instance without copying when the cached type has `[ImmutableObject(true)]`. `MemoryCacheOptions.SizeLimit` works with it. Exceptions are not cached and reach the caller unchanged.
- Refit reads only the headers before returning. Calling `response.Content.LoadIntoBufferAsync(token)` in the innermost handler makes the retry, both timeouts and the measured time cover the body too.
- `dotnet test` needs `"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`.

## Review Focus

1. **A product without a real price** (`0` or empty, "call for price"): it must be skipped, not listed as the cheapest offer. Task 7.
2. **A shop answering `200` with an HTML page** (maintenance or bot check): treated as a failure, and the other shops still answer. Tasks 6 and 10.
3. **`Retry-After` of `0` or a date in the past**: the default one-minute pause applies, so we don't call again at once. Task 6.
4. **A parameter that can't be read**, such as `minPrice=abc`: `400` with `ProblemDetails`, not an empty answer or `500`. Task 10.
5. **Empty optional parameters**, such as `?search=rtx&shop=&currency=`, which forms and API tools often send: treated as not given. Task 10.

## File Structure

```
Directory.Build.props  Directory.Packages.props    shared build settings and versions
src/ShopApiAggregator.Domain/
  Offers/        Shop, Offer, PricedOffer
  Currencies/    Currency, ExchangeRates
  Statistics/    PerformanceBucket, BucketLimits, BucketStatistics, ApiStatistics,
                 PerformanceWindow, AnomalyRule
src/ShopApiAggregator.Application/
  Sources/       IShopConnector, IExchangeRateSource, ISourceGateway, CacheLifetimes
  Offers/        OfferQuery, OfferSort, OfferSearch, SearchText
  Currencies/    CurrencyCatalog
  Statistics/    IStatisticsStore
  Settings/      ISettings, SettingsRegistration, PositiveAttribute
  ApplicationRegistration
src/ShopApiAggregator.Infrastructure/
  Logging/       LogTemplates
  Http/          HttpSettings, CallerTokenHandler, RequestLimiter, RequestLimitHandler, SourceName,
                 RequestLimitReachedException, StatisticsHandler, SourceHttpClientRegistration
  Sources/       CachedSourceGateway, CachedValue, SourcePause, SourcePausedException, CacheSizeSettings,
                 CacheClock, SourceMetrics, SourceOutcome, SourceGatewayRegistration
  Shops/         ShopSettings, ShopKind, ShopRegistration, ProductReader, Shopify/, WooCommerce/
  Currencies/    ExchangeRateSettings, ExchangeRateRegistration, Frankfurter/
  Statistics/    StatisticsSettings, AnomalySettings, RunningAverage, ApiRecorder, InMemoryStatisticsStore,
                 StatisticsRegistration, AnomalyMonitor, AnomalyService
  InfrastructureRegistration
src/ShopApiAggregator.Api/
  Offers/  Shops/  Currencies/  Statistics/  Auth/  Telemetry/
  Program.cs  ConfigureServices.cs  ConfigureApp.cs
tests/
  Directory.Build.props
  ShopApiAggregator.{Domain,Application,Infrastructure,Api}.Tests/
```

---

### Task 1: The four projects

**Files:**
- Create: `Directory.Build.props`, `Directory.Packages.props`, `tests/Directory.Build.props`
- Create: `.csproj` files for Domain, Application and Infrastructure
- Move: `src/ShopApiAggregator/` to `src/ShopApiAggregator.Api/` with `git mv`, including the `.csproj`
- Modify: `ShopApiAggregator.slnx`, `global.json`, `compose.yaml`, `src/ShopApiAggregator.Api/Dockerfile`, `src/ShopApiAggregator.Api/Program.cs`

**Interfaces:**
- Produces: a solution that builds with warnings as errors.

This task only restructures, so it has no tests of its own.

- [x] **Step 1: Add the shared build settings.**
  - `Directory.Build.props`: `net10.0`, `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `InternalsVisibleTo` for `$(MSBuildProjectName).Tests`, and `GenerateDocumentationFile`, which makes the compiler report public members without XML docs.
  - `tests/Directory.Build.props`: imports the one above, then `OutputType` = `Exe`, `IsPublishable` = `false`, `GenerateDocumentationFile` = `false`, and TUnit, NSubstitute and NSubstitute.Analyzers.CSharp for every test project.
  - `Directory.Packages.props`, with central package management:

| Package | Version |
|---|---|
| Refit | 18.2.1 |
| Microsoft.Extensions.Caching.Hybrid, Microsoft.Extensions.Http.Resilience | 10.11.1 |
| Microsoft.Extensions.TimeProvider.Testing, Microsoft.Extensions.Diagnostics.Testing | 10.11.1 |
| Microsoft.AspNetCore.OpenApi, Microsoft.AspNetCore.Authentication.JwtBearer, Microsoft.AspNetCore.Mvc.Testing | 10.0.16 |
| Other `Microsoft.Extensions.*` abstractions, where needed | 10.0.16 |
| OpenTelemetry.Extensions.Hosting, OpenTelemetry.Exporter.OpenTelemetryProtocol | 1.22.0 |
| TUnit | 1.96.0 |
| NSubstitute, NSubstitute.Analyzers.CSharp | 6.2.0, 1.0.17 |

- [x] **Step 2: Restructure.** Move the project and create the others. References: Application → Domain, Infrastructure → Application, Api → Application and Infrastructure. Each test project is created, references the project it tests and joins the `.slnx` in the task with its first test (2, 4, 5 and 10), because a test project without tests fails with "zero tests ran".

- [x] **Step 3: Update `global.json`.** Keep the owner's uncommitted change (`10.0.400`, `latestFeature`) and add the test runner setting from Global Constraints.

- [x] **Step 4: Remove the weather sample from `Program.cs`,** leaving the OpenAPI setup and `app.Run()`.

- [x] **Step 5: Update Docker.** The `Dockerfile` copies `global.json`, both `Directory.*.props` files and the four `src` `.csproj` files before `dotnet restore src/ShopApiAggregator.Api/ShopApiAggregator.Api.csproj`, and starts `ShopApiAggregator.Api.dll`. `compose.yaml` points to the new path.

- [x] **Step 6: Verify.** `dotnet build ShopApiAggregator.slnx` gives 0 warnings, `docker compose build` succeeds, and the app starts with `dotnet run --project src/ShopApiAggregator.Api` and serves `/openapi/v1.json`.

- [x] **Step 7: Commit** `Split the solution into four projects`

---

### Task 2: Offers and currency conversion

**Files:**
- Create: `src/ShopApiAggregator.Domain/Offers/{Shop,Offer,PricedOffer}.cs`, `src/ShopApiAggregator.Domain/Currencies/{Currency,ExchangeRates}.cs`
- Test: `tests/ShopApiAggregator.Domain.Tests/Currencies/ExchangeRatesTests.cs`

**Interfaces:**
- Produces:

```csharp
public sealed record Shop(string Name, Uri Website);
public sealed record Offer(string Shop, string Name, string Category, decimal Price, string Currency, bool InStock, Uri Url);
public sealed record PricedOffer(Offer Offer, decimal? ConvertedPrice, string ConvertedCurrency);
public sealed record Currency(string Code, string Name);

public sealed record ExchangeRates(IReadOnlyDictionary<string, decimal> Rates)   // against any shared base currency
{
  public static ExchangeRates None { get; }                          // no rates at all
  public decimal? Convert(decimal amount, string from, string to);   // null when a rate is missing
}
```

`ExchangeRates` ignores the case of currency codes. So that answers always show them in upper case, codes are converted with `ToUpperInvariant` where they enter the application: from the user (Task 10), the shop settings and WooCommerce (Task 7), and Frankfurter (Task 8).

- [x] **Step 1: Write the failing tests** with rates `EUR 1`, `INR 99.73`, `NZD 1.9851`, `USD 1.0675`:

| Test | Assertion |
|---|---|
| `Convert_ToBaseCurrency_DividesByRate` | `Convert(3199m, "NZD", "EUR")` is `1611.51m` |
| `Convert_FromBaseCurrency_MultipliesByRate` | `Convert(100m, "EUR", "USD")` is `106.75m` |
| `Convert_TwoOtherCurrencies_GoesThroughBaseCurrency` | `Convert(107618m, "INR", "USD")` is `1151.93m` |
| `Convert_SmallAmount_RoundsOnlyTheResult` | `Convert(1m, "NZD", "INR")` is `50.24m`; rounding the euro step too would give `49.87m` |
| `Convert_HalfCent_RoundsUp` | `0.125m` at a rate of 1 is `0.13m` |
| `Convert_SameCurrency_ReturnsAmountUnchanged` | `Convert(10.005m, "INR", "INR")` is `10.005m`, also on `None` |
| `Convert_LowerCaseCode_FindsRate`, `Convert_LowerCaseRates_FindsRate`, `Convert_SameCurrencyInDifferentCase_ReturnsAmountUnchanged` | Case makes no difference in the codes asked for, in the rates, or when both currencies are the same |
| `Convert_RateMissing_ReturnsNull` | `Convert(1m, "INR", "XXX")`, `Convert(1m, "XXX", "INR")` and `None.Convert(1m, "INR", "EUR")` are `null` |

- [x] **Step 2: Run** `dotnet test --project tests/ShopApiAggregator.Domain.Tests`. Expected: build error, the types don't exist.
- [x] **Step 3: Implement the types.** Round once, at the end: two decimals, `MidpointRounding.AwayFromZero`.
- [x] **Step 4: Run the tests.** Expected: PASS.
- [x] **Step 5: Commit** `Add offers and currency conversion`

---

### Task 3: Statistics rules

**Files:**
- Create: the six files in `src/ShopApiAggregator.Domain/Statistics/`
- Test: `tests/ShopApiAggregator.Domain.Tests/Statistics/{BucketLimitsTests,AnomalyRuleTests}.cs`

**Interfaces:**
- Produces:

```csharp
public enum PerformanceBucket { Fast, Average, Slow }
public sealed record BucketLimits(double FastBelowMs, double SlowAboveMs) { public PerformanceBucket Classify(double milliseconds); }
public sealed record BucketStatistics(PerformanceBucket Bucket, long Requests, double? AverageResponseTimeMs);
public sealed record ApiStatistics(string Name, long TotalRequests, long FailedRequests, double? AverageResponseTimeMs, IReadOnlyList<BucketStatistics> Buckets);
public sealed record PerformanceWindow(double? OverallAverageMs, double? RecentAverageMs, int RecentRequests);
public sealed record AnomalyRule(double PercentAbove, int MinimumRequests) { public bool IsAnomaly(PerformanceWindow window); }
```

- [x] **Step 1: Write the failing tests.**
  - `Classify_BoundaryValue_ReturnsExpectedBucket`, limits 100 and 200: `99.9` Fast, `100` Average, `200` Average, `200.1` Slow.
  - `IsAnomaly_…`, rule 50 % and 3 requests, overall average 100: recent `150.1` with 3 requests is `true`; `150` with 3 is `false`; `120` with 3 is `false`; `500` with 2 is `false`; no averages with 0 requests is `false`.
- [x] **Step 2: Run the Domain tests.** Expected: build error.
- [x] **Step 3: Implement the types.**
- [x] **Step 4: Run the Domain tests.** Expected: PASS.
- [x] **Step 5: Commit** `Add statistics and anomaly rules`

---

### Task 4: Searching, filtering and sorting

**Files:**
- Create: everything under `src/ShopApiAggregator.Application/` from File Structure
- Test: `tests/ShopApiAggregator.Application.Tests/Offers/{OfferSearchTests,SearchTextTests}.cs`, `tests/ShopApiAggregator.Application.Tests/Currencies/CurrencyCatalogTests.cs`, `tests/ShopApiAggregator.Application.Tests/ApplicationRegistrationTests.cs`

**Interfaces:**
- Consumes: Task 2 and 3 types.
- Produces:

```csharp
public interface IShopConnector            // one per shop; throws when the shop fails
{
  Shop Shop { get; }
  Task<IReadOnlyList<Offer>> SearchAsync(string search, CancellationToken cancellationToken);
}

public interface IExchangeRateSource       // throws when it fails
{
  string Name { get; }
  Task<ExchangeRates> GetRatesAsync(CancellationToken cancellationToken);
  Task<IReadOnlyList<Currency>> GetCurrenciesAsync(CancellationToken cancellationToken);
}

public interface ISourceGateway            // cache, pause and metric; null means unavailable
{
  Task<T?> GetAsync<T>(string source, string key, TimeSpan lifetime, Func<CancellationToken, Task<T>> fetch, CancellationToken cancellationToken)
    where T : class;
}

public interface IStatisticsStore
{
  void Record(string api, TimeSpan duration, bool failed);
  IReadOnlyList<ApiStatistics> Read();
  PerformanceWindow ReadWindow(string api);
}

public sealed record CacheLifetimes        // section "Cache", registered by AddApplication
{
  public TimeSpan ShopResults { get; init; }     // 10 min
  public TimeSpan ExchangeRates { get; init; }   // 6 h
  public TimeSpan Currencies { get; init; }      // 6 h
}
public enum OfferSort { Relevance, Price, Name }
public sealed record OfferQuery(string Search, string? Shop, string? Category, string Currency, decimal? MinPrice, decimal? MaxPrice, bool? InStock, OfferSort SortBy, bool Descending);

public sealed class OfferSearch { public Task<IReadOnlyList<PricedOffer>> SearchAsync(OfferQuery query, CancellationToken cancellationToken); }
public sealed class CurrencyCatalog
{
  public Task<IReadOnlyList<Currency>?> GetAsync(CancellationToken cancellationToken);   // sorted by code, null when unavailable
  public Task<bool> IsAcceptedAsync(string code, CancellationToken cancellationToken);
}
internal static class SearchText { public static string Normalise(string search); }
public static IServiceCollection AddApplication(this IServiceCollection services);
```

Gateway keys: `offers:{normalised search}`, `rates`, `currencies`. The normalised text is also what the shop is asked for.

- [x] **Step 1: Write the failing tests.** Substitute the connectors and the rate source, and use a small gateway fake that runs `fetch` and returns `null` when it throws.

| Test | Assertion |
|---|---|
| `Normalise_ExtraSpacesAndCase_ReturnsSameText` | `" RTX   5070 "` gives `"rtx 5070"` |
| `SearchAsync_SeveralShops_StartsAllAtOnce` | Each connector and the rates wait on a `TaskCompletionSource`; all have been called before any is released |
| `SearchAsync_AnyShop_IsAskedThroughTheGatewayWithNormalisedText` | The shop is asked for `rtx 5070`; the gateway gets the keys and lifetimes above |
| `SearchAsync_ShopFails_ReturnsOtherOffers` | Only the working shop's offers are returned |
| `SearchAsync_RatesUnavailable_ConvertsOnlyTheSameCurrency` | `ConvertedPrice` is `null` for INR to EUR, and equals the price when INR is chosen |
| `SearchAsync_ShopGiven_CallsOnlyThatShop` | `"elitehubs"` finds EliteHubs; the other connectors get no call |
| `SearchAsync_CategoryGiven_MatchesPartOfText` | `"graphic"` keeps "Graphic Card", "Graphic Cards" and "Nvidia GeForce Graphics Card", and drops "Ready To Ship Gaming" |
| `SearchAsync_PriceRange_IsInclusiveInChosenCurrency` | Offers exactly at both limits stay; an offer with no converted price is dropped |
| `SearchAsync_OnePriceLimit_DropsUnconvertedOffers` | With only a lowest or only a highest price, an offer with no converted price is still dropped |
| `SearchAsync_InStockGiven_KeepsMatching` | `true` and `false` each keep only their own |
| `SearchAsync_Relevance_InterleavesShops` | Shops `A1 A2 A3` and `B1` give `A1 B1 A2 A3`; `Descending` changes nothing |
| `SearchAsync_SortByPrice_PutsMissingPricesLast` | Holds for ascending and descending |
| `SearchAsync_SortByName_IgnoresCase` | `alpha, Beta, gamma`, and reversed when descending |
| `SearchAsync_CallerLeaves_ThrowsOperationCanceled` | Cancelling the token cancels the search |
| `AddApplication_…` | Cache times come from the settings; without settings the defaults apply; zero or negative times stop the startup, naming the setting |
| `IsAcceptedAsync_…` | `EUR` is accepted without asking the source; a listed code is accepted; an unlisted one is not; with no list, `ABC` is accepted and `AB1` is not |

- [x] **Step 2: Run** `dotnet test --project tests/ShopApiAggregator.Application.Tests`. Expected: build error.
- [x] **Step 3: Implement.** Start the rates and all connectors before awaiting any of them. Keep filtering and sorting in private methods of `OfferSearch`. Use `ExchangeRates.None` when the gateway returns `null`.
- [x] **Step 4: Run the tests.** Expected: PASS.
- [x] **Step 5: Commit** `Add offer search with filtering, sorting and currencies`

---

### Task 5: Statistics store and the HTTP pipeline

**Files:**
- Create: everything under `src/ShopApiAggregator.Infrastructure/Http/`, `SettingsValidation.cs`, and `Statistics/{StatisticsSettings,AnomalySettings,RunningAverage,ApiRecorder,InMemoryStatisticsStore,StatisticsRegistration}.cs`. The store needs the anomaly window, so `AnomalySettings` is created here with all four of its values
- Test: `tests/ShopApiAggregator.Infrastructure.Tests/{FakeHttpHandler,TestClock,TestServices,TestGuard,StalledContent}.cs`, `Statistics/{InMemoryStatisticsStoreTests,StatisticsRegistrationTests}.cs`, `Http/{RequestLimiterTests,SourceHttpClientRegistrationTests,SourceHttpClientTests,TestSourceClient}.cs`

**Interfaces:**
- Consumes: `IStatisticsStore`, `BucketLimits`, `PerformanceWindow`.
- Produces:

```csharp
public sealed record HttpSettings   // section "Http"
{
  public TimeSpan AttemptTimeout { get; init; }    // 5 s
  public TimeSpan TotalTimeout { get; init; }      // 12 s
  public TimeSpan RetryDelay { get; init; }        // 500 ms, with jitter
  public int RequestsPerMinute { get; init; }      // 30
  public TimeSpan DefaultPause { get; init; }      // 1 min
  public TimeSpan MaxPause { get; init; }          // 1 h
}
public sealed class RequestLimitReachedException : Exception;
public sealed class RequestLimiter { public bool TryTake(string source); }
internal static IServiceCollection AddSourceHttp(this IServiceCollection services);          // settings and limiter, call once
internal static IServiceCollection AddRequestStatistics(this IServiceCollection services);   // settings and store, call once
internal static IHttpClientBuilder AddSourceHttpClient(this IServiceCollection services, string source, Uri address);
internal static OptionsBuilder<T> ValidatePositive<T, TValue>(this OptionsBuilder<T> builder, string name, Func<T, TValue> read);
// AddSourceHttpClient also registers a SourceName, from which the store learns which sources exist

// InMemoryStatisticsStore(IEnumerable<string> apis, BucketLimits limits, TimeSpan window, TimeProvider time)
// FakeHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> answer), with a Requests list; sets RequestMessage
```

- [x] **Step 1: Write the failing store tests.**
  - `Read_NoRequests_ListsEveryApi`: zero counts, `null` averages, three buckets.
  - `Record_MixedDurations_FillsBuckets`: 50, 150 and 400 ms with the last one failed give total 3, failed 1, average 200, one request per bucket.
  - `Record_ManyThreads_LosesNothing`: 8 tasks of 10,000 records give 80,000, while a parallel reader always sees bucket counts adding up to the total.
  - `ReadWindow_OldRequests_AreLeftOut`: 100 ms, then 6 minutes later 300 ms, gives overall 200, recent 300, 1 recent request.
- [x] **Step 2: Write the failing pipeline tests,** with `AddSourceHttpClient("Shop", …)`, a `FakeHttpHandler` and a `FakeTimeProvider`:

| Test | Assertion |
|---|---|
| `TryTake_LimitReached_RefusesUntilAMinutePasses` | 30 succeed, the 31st fails, another source still succeeds, and after 1 minute it succeeds again |
| `Send_ServerErrorThenOk_RetriesOnce` | `502` then `200`: 2 requests, 2 recorded, 1 failed |
| `Send_ServerErrorTwice_StopsAfterOneRetry` | 2 requests, the answer is `502` |
| `Send_TooManyRequests_IsNotRetried` | 1 request, recorded as failed |
| `Send_BodyStalls_TimesOutAndCountsFailures` | An answer whose body never ends: `TimeoutRejectedException`, 2 recorded as failed with at least 5 s each |
| `Send_CallerLeaves_RecordsNothing` | The caller cancels during the request: 0 recorded |
| `Send_LimitReached_ThrowsWithoutRequestOrRecord` | `RequestLimitReachedException`, no request sent, nothing recorded |
| `Send_RetryWouldPassTheLimit_IsNotSent` | The retry counts against the limit too |
| `Send_TotalTimePasses_StopsDuringTheRetry` | With a total of 7 s, the retry is cut off after 2 s |
| `Send_ServerErrorWithRetryAfter_StillUsesTheShortDelay` | `503` with `Retry-After: 300` is retried after 375 to 625 ms |
| `Send_ConnectionFails_RetriesOnce` | 2 recorded, both failed |
| `AddSourceHttp_…`, `AddRequestStatistics_…` | Defaults apply without settings, settings are used, and invalid ones stop the startup, naming the setting |

- [x] **Step 3: Run** `dotnet test --project tests/ShopApiAggregator.Infrastructure.Tests`. Expected: build error.
- [x] **Step 4: Implement the store.** One lock per API protects its totals, buckets and the queue of recent timings. Drop timings older than the window on every record and read.
- [x] **Step 5: Implement the pipeline.** `HttpClient.Timeout` is infinite and the `User-Agent` is `ShopApiAggregator`. Handler order, outermost first:
  1. `CallerTokenHandler` stores the caller's token in `request.Options`.
  2. `AddResilienceHandler` with total timeout, one retry, then attempt timeout, using the registered `TimeProvider`. Retry only `HttpRequestException`, `TimeoutRejectedException` and `5xx`. `ShouldRetryAfterHeader` is `false`, so a long `Retry-After` can't use up the total time; the pause handles it.
  3. `RequestLimitHandler` counts in a sliding one-minute window.
  4. `StatisticsHandler` times the request including `LoadIntoBufferAsync`. When cancelled, it records a failure only if the token from step 1 is not cancelled.
- [x] **Step 6: Run the tests.** Expected: PASS.
- [x] **Step 7: Commit** `Add request statistics, retries, timeouts and the request limit`

---

### Task 6: Cache, pause and source metric

**Files:**
- Create: everything under `src/ShopApiAggregator.Infrastructure/Sources/`, and `Logging/LogTemplates.cs`
- Test: `tests/ShopApiAggregator.Infrastructure.Tests/Sources/{CachedSourceGatewayTests,SourcePauseTests,PassThroughCache,ITestApi}.cs`

**Interfaces:**
- Consumes: `ISourceGateway`, `HttpSettings`, `RequestLimitReachedException`.
- Produces:

```csharp
public sealed record CacheSizeSettings   // section "Cache", next to CacheLifetimes from Task 4
{
  public long SizeLimitBytes { get; init; }      // 52428800
}
internal enum SourceOutcome { Fetched, Cached, Unavailable }
public sealed class SourceMetrics            // meter "Nibour.ShopApiAggregator.Sources"
{
  public const string MeterName = "Nibour.ShopApiAggregator.Sources";
}
internal sealed class SourcePause { public bool IsPaused(string source); public TimeSpan Pause(string source, RetryConditionHeaderValue? retryAfter); }   // returns the length, for the log
internal static IServiceCollection AddSourceGateway(this IServiceCollection services);
```

- [x] **Step 1: Write the failing tests** with the real `HybridCache`, a `FakeTimeProvider` and `MetricCollector<long>`:

| Test | Assertion |
|---|---|
| `Pause_…` | No header: paused at 59 s, free at 60 s. `300`: 5 minutes. `7200`: capped at 1 hour. A date 2 minutes ahead: 2 minutes. **`0` and a past date: 1 minute.** Another source is not paused, and a shorter pause never cuts a longer one short |
| `GetAsync_SecondCall_UsesCache` | One fetch; outcomes `fetched`, then `cached` |
| `GetAsync_LifetimePassed_FetchesAgain` | One fetch at 9 minutes, two at 11 |
| `GetAsync_SameKeyAtOnce_FetchesOnce` | 20 parallel calls, 1 fetch |
| `GetAsync_FetchFails_ReturnsNullAndPauses` | `null`, and the next call with another key returns `null` without a fetch |
| `GetAsync_PausedButCached_ReturnsCachedValue` | Key A cached, key B fails, key A is still returned |
| `GetAsync_FailureThenPauseEnds_FetchesAgain` | The failure was not cached |
| `GetAsync_TooManyRequests_PausesForRetryAfter` | A Refit `ApiException` with `Retry-After: 300` pauses for 5 minutes |
| **`GetAsync_HtmlInsteadOfJson_ReturnsNullAndPauses`** | A call through a small Refit interface in the test, answered with `200` and `<html>` |
| `GetAsync_LimitReached_ReturnsNullWithoutPause` | `null`, and the source is not paused |
| `GetAsync_OneOfTwoCallersLeaves_OtherStillGetsResult` | The first gets `OperationCanceledException`, the second the value, with no pause |
| `GetAsync_FetchCancelledByCaller_DoesNotPause`, `GetAsync_OnlyCallerLeaves_CancelsTheFetch` | When nobody waits any more, the fetch is cancelled, with no pause, warning or result |
| `GetAsync_SharedFetchFails_PausesOnce` | 5 parallel calls that fail together log one warning |
| `GetAsync_RealData_IsCached` | Offers, currencies and rates come back from the cache as the same instance |
| `GetAsync_ManyKeys_StaysWithinSizeLimit` | With a 20,000-byte limit and 200 values of 1,000 characters, `MemoryCache` keeps fewer than 25 entries |

- [x] **Step 2: Run the Infrastructure tests.** Expected: build error.
- [x] **Step 3: Implement.**
  - The pause check, the fetch and the call to `Pause` all happen inside the `HybridCache` factory, so shared calls fail and pause once.
  - The factory throws `SourcePausedException` when paused. Outside it, every failure becomes `null`, except cancellation by this caller.
  - Refit may wrap exceptions, so look for `RequestLimitReachedException` and `ApiException` through `InnerException` too.
  - Cached type: `[ImmutableObject(true)] internal sealed record CachedValue<T>(T Value)`. Cache key: `{source}:{key}`.
  - Counter `nibour.offers.source_results`, unit `{result}`, description `How each source's data was obtained`, tags `nibour.source.name` and `nibour.source.result` (`fetched`, `cached`, `unavailable`).
  - Log one warning when a source fails, with its name and the length of the pause.
- [x] **Step 4: Run the tests.** Expected: PASS.
- [x] **Step 5: Commit** `Add the source gateway with cache, pause and metric`

---

### Task 7: Shop connectors

**Files:**
- Modify: `src/ShopApiAggregator.Infrastructure/Logging/LogTemplates.cs`
- Create: everything under `src/ShopApiAggregator.Infrastructure/Shops/`: `Shopify/{IShopifyApi,ShopifyJson,ShopifyProduct,ShopifyConnector}.cs` and the response records, and the same for `WooCommerce/`
- Test: `tests/ShopApiAggregator.Infrastructure.Tests/Shops/{ShopifyConnectorTests,WooCommerceConnectorTests,ShopRegistrationTests,FakeShop}.cs`

**Interfaces:**
- Consumes: `IShopConnector`, `AddSourceHttpClient`.
- Produces:

```csharp
public enum ShopKind { Shopify, WooCommerce }
public sealed record ShopSettings   // list in section "Shops"
{
  public string? Name { get; init; }
  public ShopKind? Kind { get; init; }
  public Uri? Address { get; init; }
  public string? Currency { get; init; }   // Shopify only
}
internal static IServiceCollection AddShops(this IServiceCollection services, IConfiguration configuration);

internal interface IShopifyApi
{
  [Get("/search/suggest.json?resources[type]=product&resources[limit]=10")]
  Task<ShopifySearchResponse> SearchProductsAsync([AliasAs("q")] string search, CancellationToken cancellationToken);
}
internal interface IWooCommerceApi
{
  [Get("/wp-json/wc/store/v1/products?per_page=10")]
  Task<IReadOnlyList<JsonElement>> SearchProductsAsync(string search, CancellationToken cancellationToken);
}
```

- [x] **Step 1: Write the failing connector tests** with these answers.

Shopify, address `https://elitehubs.com/`, currency `INR`:
```json
{"resources":{"results":{"products":[
 {"title":"ASUS Prime Geforce RTX 5070 12GB NVIDIA Graphic Card","type":"Graphic Card","price":"114837.00","available":true,"url":"/products/asus-prime-geforce-rtx-5070?_pos=1&_ss=e"},
 {"title":"Broken product","type":"Graphic Card","price":"not a price","available":true,"url":"/products/broken"},
 {"title":"Call for price","type":"Graphic Card","price":"0.00","available":true,"url":"/products/call"}]}}}
```
WooCommerce, address `https://kryptronix.in/`:
```json
[{"name":"Zotac RTX 5070 Solid &#8211; 12GB","permalink":"https://kryptronix.in/product/zotac-rtx-5070/","is_in_stock":false,"prices":{"price":"7499000","currency_code":"INR","currency_minor_unit":2},"categories":[{"name":"Graphic Cards"}]},
 {"name":"No category","permalink":"https://kryptronix.in/product/none/","is_in_stock":true,"prices":{"price":"500","currency_code":"JPY","currency_minor_unit":0},"categories":[]},
 {"name":"Call for price","permalink":"https://kryptronix.in/product/call/","is_in_stock":true,"prices":{"price":"","currency_code":"INR","currency_minor_unit":2},"categories":[]}]
```

| Test, for both unless noted | Assertion |
|---|---|
| `SearchAsync_Products_ReturnsOffers` | Shopify: price `114837.00`, `INR`, in stock, URL `https://elitehubs.com/products/asus-prime-geforce-rtx-5070`. WooCommerce: name `Zotac RTX 5070 Solid – 12GB`, price `74990.00`, category `Graphic Cards`, not in stock; the second product costs `500` `JPY` with an empty category |
| **`SearchAsync_BrokenOrUnpricedProducts_SkipsAndLogsThem`** | Only the good products are returned, with one warning for each skipped one |
| `SearchAsync_LowerCaseCurrency_ReturnsUpperCase` | `inr` in the shop settings (Shopify) or in the answer (WooCommerce) gives `INR` |
| `SearchAsync_NoProducts_ReturnsEmptyList` | |
| `SearchAsync_UnexpectedJson_Throws` | `{}` for Shopify, `{"code":"error"}` for WooCommerce |
| `SearchAsync_SpecialCharacters_AreEncoded` | Searching `rtx 5070 & ü+` sends it as `rtx%205070%20%26%20%C3%BC%2B`, in `q` and in `search` |

- [x] **Step 2: Write the failing registration tests.** `AddShops_SecondShopifyShopInSettings_RegistersBoth` needs only settings. `AddShops_InvalidSettings_ThrowsNamingTheProblem` covers a missing name, kind or address, a Shopify shop without currency, two shops whose names differ only in case, a shop named `Frankfurter`, an unknown kind, an unreadable or incomplete address, a currency that isn't three letters, and no shops at all.
- [x] **Step 3: Run the Infrastructure tests.** Expected: build error.
- [x] **Step 4: Implement.**
  - One `JsonSerializerContext` per kind, with `JsonSerializerDefaults.Web`, `RespectNullableAnnotations` and `RespectRequiredConstructorParameters`, so missing fields are errors.
  - Products are read as `JsonElement` and converted one at a time by the shared `ProductReader`, which skips and logs unreadable products and those with a price of zero or less.
  - Log each skipped product with its position, the shop and the reason (`LogProductSkipped`).
  - Connectors are singletons that take a new client from `IHttpClientFactory` for every search.
  - The shops are read directly from the configuration, not through options: each shop needs its own HTTP client, which must be registered before options can be read.
  - Read each shop's section on its own. Reading the list at once silently drops a shop with an unreadable value.
  - `AddShops` checks the settings at registration and throws `InvalidOperationException` naming the shop and the problem.
- [x] **Step 5: Run the tests.** Expected: PASS.
- [x] **Step 6: Commit** `Add Shopify and WooCommerce connectors`

---

### Task 8: Exchange rates and registration

**Files:**
- Create: `src/ShopApiAggregator.Infrastructure/Currencies/{ExchangeRateSettings,ExchangeRateRegistration}.cs`, `Currencies/Frankfurter/{IFrankfurterApi,FrankfurterJson,FrankfurterRate,FrankfurterCurrency,FrankfurterSource}.cs`, `InfrastructureRegistration.cs`
- Modify: `src/ShopApiAggregator.Api/appsettings.json`, `Http/SourceHttpClientRegistration.cs` (an overload that gets the address from options), `src/ShopApiAggregator.Application/SettingsValidation.cs` (`IsWebAddress`, and moved here from Infrastructure), `src/ShopApiAggregator.Application/ApplicationRegistration.cs` (uses `ValidatePositive`), and `Shops/ShopRegistration.cs`, which uses the name from `FrankfurterSource` instead of its own constant
- Test: `tests/ShopApiAggregator.Infrastructure.Tests/Currencies/FrankfurterSourceTests.cs`, `InfrastructureRegistrationTests.cs`, `FakeClientFactory.cs`

**Interfaces:**
- Consumes: `IExchangeRateSource`, everything registered in Tasks 5 to 7.
- Produces: `FrankfurterSource` with `Name` = `"Frankfurter"`, calling `/v2/rates?base=EUR` and `/v2/currencies`, and `public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)`.

- [x] **Step 1: Write the failing tests.**

```json
[{"date":"2026-12-30","base":"EUR","quote":"EUR","rate":1.0},{"date":"2026-12-29","base":"EUR","quote":"INR","rate":99.73},{"date":"2026-12-29","base":"EUR","quote":"BAD","rate":0}]
[{"iso_code":"NZD","name":"New Zealand Dollar","type":"currency"},{"iso_code":"BTC","name":"Bitcoin","type":"crypto"},{"iso_code":"XAU","name":"Gold","type":"metal"}]
```

  - `GetRatesAsync_Rates_ReturnsThemAgainstEuro`: INR is `99.73`; a rate of zero or less is left out; EUR is `1` even if the answer doesn't list it.
  - `GetRatesAsync_NoUsableRates_Throws` and `GetCurrenciesAsync_NoCurrencies_Throws`, so a useless answer isn't cached for 6 hours.
  - `GetCurrenciesAsync_MixedTypes_ReturnsOnlyCurrencies`: only NZD.
  - `AddInfrastructure_AppSettings_RegistersAllSources`: with the real `appsettings.json`, there are three connectors, and the store lists `Computer Lounge`, `EliteHubs`, `Kryptronix` and `Frankfurter`.
  - `AddInfrastructure_AppSettings_AreValidAndMatchTheDefaults`: every section in the file has the same values as the defaults in the code.
  - `AddInfrastructure_…ExchangeRateAddress…`: the address comes from the settings, and an invalid one stops the startup.
- [x] **Step 2: Run the Infrastructure tests.** Expected: FAIL.
- [x] **Step 3: Implement.** Add the `ExchangeRates` section, and check that `appsettings.json` now has all of these:

```json
"Shops": [
  { "Name": "Computer Lounge", "Kind": "Shopify", "Address": "https://www.computerlounge.co.nz/", "Currency": "NZD" },
  { "Name": "EliteHubs", "Kind": "Shopify", "Address": "https://elitehubs.com/", "Currency": "INR" },
  { "Name": "Kryptronix", "Kind": "WooCommerce", "Address": "https://kryptronix.in/" }
],
"ExchangeRates": { "Address": "https://api.frankfurter.dev/" },
"Cache": { "ShopResults": "00:10:00", "ExchangeRates": "06:00:00", "Currencies": "06:00:00", "SizeLimitBytes": 52428800 },
"Http": { "AttemptTimeout": "00:00:05", "TotalTimeout": "00:00:12", "RetryDelay": "00:00:00.500", "RequestsPerMinute": 30, "DefaultPause": "00:01:00", "MaxPause": "01:00:00" },
"Statistics": { "FastBelowMs": 100, "SlowAboveMs": 200 },
"Anomalies": { "Interval": "00:01:00", "Window": "00:05:00", "PercentAbove": 50, "MinimumRequests": 3 }
```

  Every section except `Shops` uses the options pattern from Global Constraints, with these values as defaults. Validate at startup that times, counts and the size limit are positive, that `AttemptTimeout` is not above `TotalTimeout`, and that `FastBelowMs` is not above `SlowAboveMs`.
- [x] **Step 4: Run the tests.** Expected: PASS.
- [x] **Step 5: Commit** `Add exchange rates from Frankfurter and register all sources`

---

### Task 9: Anomaly check

**Files:**
- Create: `src/ShopApiAggregator.Infrastructure/Statistics/{AnomalyMonitor,AnomalyService}.cs`
- Modify: `src/ShopApiAggregator.Infrastructure/{InfrastructureRegistration,Logging/LogTemplates,Statistics/StatisticsRegistration}.cs` (`AddAnomalyCheck`)
- Test: `tests/ShopApiAggregator.Infrastructure.Tests/Statistics/{AnomalyMonitorTests,AnomalyServiceTests}.cs`

**Interfaces:**
- Consumes: `IStatisticsStore`, `AnomalyRule`, `AnomalySettings` from Task 5.
- Produces: `internal sealed class AnomalyMonitor { public void Check(); }` and `internal sealed class AnomalyService : BackgroundService`.

- [x] **Step 1: Write the failing tests** with a substituted store, `FakeLogger` and `FakeTimeProvider`:
  - `Check_AnomalyStarts_LogsWarningOnce`: two checks give one `Warning` containing the source, both averages and the number of recent requests.
  - `Check_AnomalyEnds_LogsInformationOnce`.
  - `Check_AnomalyReturns_LogsWarningAgain`.
  - `Check_TwoSources_AreTrackedSeparately`.
  - `Check_NothingUnusual_LogsNothing` and `Check_LimitsInSettings_AreUsed`.
  - `StopAsync_BetweenChecks_EndsQuietly`, and `AddInfrastructure_AppSettings_StartsTheAnomalyCheckWithTheApplication`.
  - `ExecuteAsync_CheckFails_KeepsRunning`: the store throws on the first interval, that error is logged, and the second interval still runs.
- [x] **Step 2: Run the Infrastructure tests.** Expected: build error.
- [x] **Step 3: Implement.** The monitor remembers which sources are currently slow. The service uses `PeriodicTimer` with the registered `TimeProvider`.
- [x] **Step 4: Run the tests.** Expected: PASS.
- [x] **Step 5: Commit** `Add the background check for slow external APIs`

---

### Task 10: Endpoints

**Files:**
- Create: `src/ShopApiAggregator.Api/Offers/{OfferEndpoints,OfferRequest,OfferRequestFilter,OfferResponse,OffersResponse}.cs`, `Shops/{ShopEndpoints,ShopResponse,ShopsResponse}.cs`, `Currencies/{CurrencyEndpoints,CurrencyResponse,CurrenciesResponse}.cs`, `Statistics/{StatisticsEndpoints,StatisticsResponse,ApiStatisticsResponse,BucketResponse}.cs`
- Modify: `src/ShopApiAggregator.Api/Program.cs`
- Test: `tests/ShopApiAggregator.Api.Tests/{ApiFactory,FakeExternalApis,ResponseReading,OfferEndpointsTests,LookupEndpointsTests,StatisticsEndpointsTests}.cs`

**Interfaces:**
- Consumes: `OfferSearch`, `CurrencyCatalog`, `IShopConnector`, `IStatisticsStore`, `AddApplication`, `AddInfrastructure`.
- Produces: `MapOfferEndpoints`, `MapShopEndpoints`, `MapCurrencyEndpoints` and `MapStatisticsEndpoints` on `IEndpointRouteBuilder`, mapped on one `/api/v1` group in `Program.cs`. JSON exactly as in the spec's Endpoints section.

`OfferRequest` is bound with `[AsParameters]`: `string? Search, Shop, Category, Currency, SortBy, SortOrder`, `decimal? MinPrice, MaxPrice`, `bool? InStock`.

- [x] **Step 1: Write the test setup.** `FakeExternalApis : HttpMessageHandler` answers by host with the samples from Tasks 7 and 8, lets a test replace one host's answer, counts requests per host and throws for unknown hosts. `ApiFactory : WebApplicationFactory<Program>` installs it for all clients through `ConfigureHttpClientDefaults`.
- [x] **Step 2: Write the failing tests.**

| Test | Assertion |
|---|---|
| `Search_AllSourcesWork_ReturnsOffersFromEveryShop` | `200`, offers from three shops, `convertedCurrency` is `EUR`, and `offers` is the only top-level field |
| `Search_CurrencyGiven_ConvertsPrices` | `currency=inr`: an INR offer's `convertedPrice` equals its `price`, and `convertedCurrency` is `INR` |
| `Search_OneShopDown_ReturnsOtherOffers` | One host answers `503`; repeat with **`200` and HTML** |
| `Search_AllShopsDown_ReturnsEmptyList` | `200` and `{"offers":[]}` |
| `Search_InvalidInput_ReturnsProblemDetails` | `400` and `application/problem+json` for: no `search`, `search=a`, 101 characters, `shop=nope` (lists the shops), `sortBy=nope` and `sortOrder=nope` (list the values), `minPrice=-1`, `minPrice=5&maxPrice=1`, `currency=ZZZ` (mentions `/api/v1/currencies`), **`minPrice=abc`, `inStock=maybe`**, and `minPrice=1,5`, which ASP.NET Core would read as 15. The `errors` field names the wrong parameter |
| `Search_UnknownCurrency_CallsNoShop` | 0 requests to the shop hosts |
| **`Search_EmptyOptionalParameters_AreIgnored`** | `?search=rtx&shop=&category=&currency=&minPrice=&maxPrice=&inStock=&sortBy=&sortOrder=` gives `200` and EUR |
| `Search_FiltersAndSorting_AreApplied` | Every filter and sort order reaches the search |
| `Search_SeveralErrors_ReportsThemTogetherWithoutAnyRequest` | All wrong parameters in one answer, 0 external requests |
| `Search_NoExchangeRates_ReturnsOffersWithoutConvertedPrices` | `convertedPrice` is `null` |
| `UnknownPath_Always_Returns404AsProblemDetails` | |
| `OpenApi_Document_DescribesEveryEndpoint` | Name, tag, summary and possible answers for each, and a description for each search parameter |
| `GetShops_Always_ListsShopsWithoutCallingThem` | Three names and websites, 0 external requests |
| `GetCurrencies_Available_ReturnsSortedList` | Only real currencies, sorted by code |
| `GetCurrencies_Unavailable_Returns503` | `ProblemDetails` |
| `GetStatistics_AfterRepeatedSearch_CountsRealRequestsOnly` | The same search twice gives 1 request per shop; bucket names are `Fast`, `Average`, `Slow` |

- [x] **Step 3: Run** `dotnet test --project tests/ShopApiAggregator.Api.Tests`. Expected: FAIL with `404`.
- [x] **Step 4: Implement.**
  - `OfferRequestFilter` collects all input errors into one `ValidationProblem`, treats empty parameters as not given (ASP.NET Core sets `400` for an empty number, which the filter undoes), and checks the currency last, only when everything else is valid.
  - `Program.cs`: `AddProblemDetails`, `UseExceptionHandler`, `UseStatusCodePages`, and `RouteHandlerOptions.ThrowOnBadRequest = false`, so unreadable parameters also give `ProblemDetails` in Development.
  - Every endpoint has a name, a tag, a summary and its possible answers for OpenAPI.
- [x] **Step 5: Run the tests.** Expected: PASS.
- [x] **Step 6: Commit** `Add offers, shops, currencies and statistics endpoints`

---

### Task 11: Login with JWT

**Files:**
- Create: `src/ShopApiAggregator.Api/Auth/{AuthSettings,SigningKeyProvider,TokenIssuer,TokenRequest,TokenResponse,AuthEndpoints,AuthRegistration,BearerSecurityTransformer}.cs`
- Modify: `Program.cs`, `appsettings.json`, `appsettings.Development.json`, `ShopApiAggregator.http`, `Directory.Packages.props`, `tests/ShopApiAggregator.Api.Tests/ApiFactory.cs` and the Task 10 tests
- Test: `tests/ShopApiAggregator.Api.Tests/AuthTests.cs`

**Interfaces:**
- Produces: `POST /api/v1/auth/token`, `AddJwtLogin(this IServiceCollection)`, `MapAuthEndpoints`, and `ApiFactory.CreateLoggedInClientAsync()`, which the Task 10 tests switch to.

Settings section `Auth`: `Issuer` and `Audience` = `ShopApiAggregator`, `TokenLifetime` = `01:00:00`, plus `Username`, `Password` and `SigningKey`. `appsettings.Development.json` contains only `Username` and `Password`, both `demo`.

- [x] **Step 1: Write the failing tests.**

| Test | Assertion |
|---|---|
| `Request_NoToken_ReturnsUnauthorized` | `401` `ProblemDetails` for offers, shops, currencies and statistics, with 0 external requests |
| `Request_InvalidToken_ReturnsUnauthorized` | Random text; signed with another key; not signed; expired; wrong audience; wrong issuer |
| `Request_ValidToken_IsAccepted` | A correct token made by the test works, so the ones above fail only because of their mistake |
| `Token_CorrectLogin_GivesAccess` | `tokenType` is `Bearer`, `expiresIn` is `3600`, and `/api/v1/shops` then answers `200` |
| `Token_WrongLogin_ReturnsUnauthorized` | Wrong password, wrong user, empty body fields |
| `Token_UnreadableBody_ReturnsBadRequest` | `400` for no body, broken JSON, and numbers instead of text |
| `Start_ProductionWithoutKeyOrUser_Fails` | `OptionsValidationException` naming the missing setting; also for a key shorter than 32 bytes |
| `Start_ProductionWithKeyAndUser_AcceptsThatUserOnly` | The configured user gets a token, `demo` does not |
| `Start_WrongSetting_Fails` | In Development too: short key, no lifetime, empty issuer or audience |
| `OpenApi_Document_DescribesBearerLogin` | `/openapi/v1.json` has a bearer scheme, required on offers but not on the token endpoint |

- [x] **Step 2: Run the Api tests.** Expected: FAIL.
- [x] **Step 3: Implement.** `.RequireAuthorization()` goes on the `/api/v1` group, and the token endpoint is `.AllowAnonymous()`. `SigningKeyProvider` creates a random 32-byte key only in Development when none is configured. Compare logins with `CryptographicOperations.FixedTimeEquals` on SHA-256 hashes. Never log the login or the token. Tokens get no extra time after they expire. `Microsoft.Bcl.Cryptography` 10.0.16 is referenced directly, because the login package would bring in 10.0.2, which has a known vulnerability (GHSA-jhxf-6qff-p2jg).
- [x] **Step 4: Run the Api tests.** Expected: PASS.
- [x] **Step 5: Commit** `Require a JWT and add the token endpoint`

---

### Task 12: OpenTelemetry metrics

**Files:**
- Create: `src/ShopApiAggregator.Api/Telemetry/MetricsRegistration.cs`
- Modify: `Program.cs`
- Test: `tests/ShopApiAggregator.Api.Tests/MetricsTests.cs`

**Interfaces:**
- Consumes: `SourceMetrics.MeterName`.
- Produces: `AddMetricsExport(this IServiceCollection, IConfiguration)`.

- [x] **Step 1: Write the failing tests.** `AddMetricsExport_NoEndpoint_RegistersNoMeterProvider`, `AddMetricsExport_EndpointSet_RegistersMeterProvider`, and `Search_Always_CountsSourceResults`: a search through the API adds one `fetched` for each source that works and one `unavailable` for a shop that is down. Also `AddMetricsExport_EndpointSet_ExportsOnlyTheChosenMeters` (with the application's name and version), `AddMetricsExport_IncompleteEndpoint_Throws` (such as `localhost:4317` without `http://`), and `Start_EndpointSet_ExportsMetrics` for the whole application.
- [x] **Step 2: Run the Api tests.** Expected: FAIL, except the tests for no endpoint and for the counter, which exists since Task 6.
- [x] **Step 3: Implement.** Only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set: OTLP over gRPC, meters `System.Net.Http`, `Microsoft.AspNetCore.Hosting` and `SourceMetrics.MeterName`, `service.name` from the assembly name and `service.version` from `InformationalVersion`. An incomplete address stops the application at startup, like every other wrong setting.
- [x] **Step 4: Run the Api tests.** Expected: PASS.
- [x] **Step 5: Commit** `Export OpenTelemetry metrics when an endpoint is configured`

---

### Task 13: Documentation and final check

**Files:**
- Create: `README.md`, `.env.sample`
- Modify: `compose.yaml`, `src/ShopApiAggregator.Api/ShopApiAggregator.http` (renamed to `ShopApiAggregator.Api.http`)

- [x] **Step 1: Update `compose.yaml`:** `ASPNETCORE_ENVIRONMENT: Development`, port `8080:8080`, and the login from an optional `.env` file: `Auth__Username: ${AUTH_USERNAME:-demo}`, `Auth__Password: ${AUTH_PASSWORD:-demo}` and `Auth__SigningKey: ${AUTH_SIGNING_KEY:-}`. `.env.sample` lists the three values with a short explanation and is committed; `.env` is git-ignored. `docker compose up` must work without a `.env`. Rider and `dotnet run` keep using `appsettings.Development.json`, because .NET doesn't read `.env` files.
- [x] **Step 2: Fill the `.http` file:** get a token (done in Task 11), then one request for each endpoint and for each filter, sort and error case.
- [x] **Step 3: Write the README** with every point in the spec's Documentation section, plus:
  - how the assignment's fallback requirement is met: cached results, and the offers of the shops that work;
  - the login in the `.http` file is saved by a script that only JetBrains editors run; elsewhere the token has to be pasted;
  - known limits: 10 offers per shop, Shopify currencies come from settings, an empty list can mean a shop was down, a price filter drops unconverted offers, tokens stop working after a restart in Development, there is one demo user and no limit on login attempts, and all data is lost on restart.
- [x] **Step 4: Verify without external calls.** `dotnet build ShopApiAggregator.slnx` with 0 warnings, and `dotnet test --solution ShopApiAggregator.slnx`. Then `docker compose up --build -d`, and follow the README's commands for the token, `/api/v1/shops` and `/api/v1/statistics`.
- [x] **Step 5: Ask the project owner** for one real search. It sends one request to each shop and one to Frankfurter. With their yes, search `rtx 5070` in the running container, compare the offers with the shops' pages, and look at the statistics. Don't repeat it on failure; read the logs first.
- [x] **Step 6: Stop the container** with `docker compose down`, and **commit** `Add the README and ready-made requests`

## After the final review

The review of the whole project found nothing critical or important, and seven small problems, all fixed:

- [x] Timeouts that Polly doesn't accept (outside 10 ms to 1 day) and a retry delay longer than the total timeout stop the application at startup.
- [x] OpenAPI marks `search` as required.
- [x] If a shop sends products and none can be read, the shop has failed. An empty list is no longer cached.
- [x] A price too large to convert gives `convertedPrice: null` instead of `500`.
- [x] `minPrice`, `maxPrice`, `inStock`, `sortBy` and `sortOrder` that contain only spaces are ignored.
- [x] No redirect to HTTPS, which only caused a warning over plain HTTP.
- [x] The README names the right SDK versions and explains how times are written.

The project owner also asked for enums instead of text in `OfferRequest`: `OfferSort` and .NET's own `ListSortDirection`. ASP.NET Core reads enums case-sensitively, so the values are now `Price` and `Descending` instead of `price` and `desc`. The statistics return `PerformanceBucket` the same way: `Fast`, `Average` and `Slow`.

The checks of single settings are now attributes on the settings classes. `[Positive]` and .NET's `[Url]` replace `ValidatePositive` and `IsWebAddress` from `SettingsValidation.cs`, which the tasks above still mention, and `[Required]` replaces `ValidateText`. The shops are not read through the options pattern, so they call `UrlAttribute.IsValid` directly.

In Development, [Scalar](https://scalar.com) (`Scalar.AspNetCore` 3.6.0) shows the API at `/scalar`. Its AI chat, MCP integration, telemetry, developer toolbar and link to its web client are switched off, so the page sends nothing to Scalar.

`POST /api/v1/auth/refresh` exchanges a refresh token for new tokens. `RefreshTokenStore` creates the refresh tokens and replaces them, and the design describes the rules. `Auth:TokenLifetime` is now 15 minutes, and `Auth:RefreshTokenLifetime` is 7 days.

`Program.cs` now only starts the application and sets the order of the middleware. `ConfigureServices.AddApiServices` registers the services, and `ConfigureApp` maps the endpoints and the Scalar page, which the tasks above still place in `Program.cs`.

`AddSettings<T>()` registers settings in one call, so the check at startup can't be forgotten. The settings classes name their section through `ISettings`, whose `SectionName` can't be a constant. `ShopSettings` keeps its constant, because the shops are not read through the options pattern.
