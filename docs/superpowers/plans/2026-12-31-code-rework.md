# Code Rework Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Apply the project owner's 14 review points to the whole solution. Endpoints and successful answers stay the same; everything else that is visible from outside is listed under [What changes from outside](#what-changes-from-outside).

**Architecture:** The four projects and their references stay. Rules move to Domain and use cases to Application. Storage, tokens and HTTP stay in Infrastructure, behind interfaces. Api keeps the endpoints, the request checks and the mapping. Where .NET, Polly or a small library already does the work, our own version goes.

**Tech Stack:** .NET 10, Minimal APIs, HybridCache, Refit, Microsoft.Extensions.Http.Resilience, TUnit, NSubstitute. New: Refit.HttpClientFactory 18.2.1 (injected Refit clients), Scrutor 7.0.0 (decorators) and Riok.Mapperly 4.3.1 (mapping).

**Spec:** `docs/superpowers/specs/2026-12-30-shop-offers-aggregator-design.md`, and the review points below.

## Review points

| # | Point | What changes | Task |
|---|---|---|---|
| 1 | Decorators | Five small gateways instead of one class that does everything | 1 |
| 2 | Logic in the right project | Search rules, price rule and statistics to Domain. Recording, report, anomaly check and login to Application | 3, 5, 6, 9 |
| 3 | No checks of library settings | The timeout checks go, because Polly has its own | 2, 4 |
| 4 | Shop settings from DI | `AddSettings<ShopCatalogSettings>()`, like all other settings | 5 |
| 5 | No pointless validation | Only annotations check settings. `IsSameCode`, `LooksLikeCode` and the hand-written parameter parsing go | 2, 5, 6, 7 |
| 6 | No useless wrappers | Among others: `CachedValue`, `SourceOutcome`, `RunningAverage`, `SourceName`, `SearchText` | 1, 3, 4, 6, 9 |
| 7 | No pointless splitting | See the rule for private methods under Global Constraints | all |
| 8 | Inject instead of calling the provider | Refit's clients are injected too. One `GetRequiredService` is left in `src/`: .NET offers nothing better for the address of Frankfurter | 1, 3, 4, 5 |
| 9 | Mappers | One Mapperly class per feature instead of `From` methods | 8 |
| 10 | No `Invalid` helper | .NET reports wrong shops itself | 5 |
| 11 | No `SigningKeyProvider` | The key is a normal setting | 2 |
| 12 | `ConcurrentDictionary` instead of `lock` | For logins, statistics and pauses | 1, 3, 9 |
| 13 | Replaceable storage | `IStatisticsStore` and `ILoginStore` only load and save, and are asynchronous | 3, 9 |
| 14 | No `JsonSerializerContext` | Two shared `JsonSerializerOptions` | 4 |

## Decisions

Approving this plan approves these:

1. **`CLAUDE.md` changes.** Two of its rules ask to extract a private method whenever a statement needs an explanation, which is where most of point 7 comes from. Task 1 replaces them.
2. **Three new packages.** Scrutor (MIT), because .NET has no way to register a decorator. Mapperly (Apache-2.0), which generates the mapping at build time and adds nothing at run time. `Refit.HttpClientFactory` (MIT) registers Refit's clients, so they can be injected. It contains Refit and replaces that reference.
3. **Other `400` answers,** see below.
4. **In the settings, the shops move from `Shops` to `ShopCatalog:Shops`.** `AddSettings<T>()` needs a class with a section of its own, and .NET checks the annotations inside a list only if the list belongs to such a class.
5. **A signing key for Development is committed,** in `appsettings.Development.json` and as the default in `compose.yaml`. The spec said that no key is ever committed, which only worked with the random key of `SigningKeyProvider`. Outside Development, the application still needs its own key to start.
6. **The pause stays our own code.** Polly's circuit breaker needs at least two failures to open and doesn't see unreadable JSON.

## What changes from outside

- **Parameters that can't be read** (`minPrice=abc`, `sortBy=nope`, no `search`) give .NET's own message in `detail`: `Failed to bind parameter "Nullable<decimal> MinPrice" from "abc".` It names the parameter but not the valid values, and other mistakes in the same request are only reported afterwards.
- **Empty parameters** such as `minPrice=` or `shop=` are an error. They used to count as missing.
- **`search`** counts spaces towards its 2 to 100 characters. They used to be removed first.
- **Settings:** the list `Shops` becomes `ShopCatalog:Shops`, with the same entries. `Http:AttemptTimeout`, `Http:TotalTimeout` and `Http:RetryDelay` move to `Http:Resilience`, in the format of Microsoft's library.
- **Retry:** `408 Request Timeout` is retried too, because the library counts it as temporary.
- **Log:** when our own request limit is reached, Polly logs an error with the address of the API. So far, nothing was logged.
- **Startup:** wrong settings still stop the application, now with .NET's own messages. Three mistakes are no longer noticed there, because no built-in annotation covers them: two shops with the same name (both then show the same offers), a Shopify shop without a currency (logged at its first search), and `FastBelowMs` above `SlowAboveMs`.
- **Metrics** are always sent, to `http://localhost:4317` if no address is set. This follows from the owner's change to `MetricsRegistration.cs`. Nothing fails if no collector is there.

## Global Constraints

- `CLAUDE.md` applies to all code. Most easily missed: XML docs on private and internal members too, no comments inside member bodies, no `null!`, `CancellationToken` on every async endpoint, logging only through `LogTemplates`.
- **A private method exists only if it is used more than once or has a meaning of its own.** Otherwise its code goes where it is used, and its explanation into the `<remarks>` of that member.
- **Settings** are records that implement `ISettings` and are registered with `AddSettings<T>()`. Every check is an annotation on the property it belongs to, such as `[Required]`, `[Url]`, `[MinLength]` or our own `[Positive]`. There is no `.Validate(…)` and no check in a registration. What a library checks itself is left to it.
- **Work on the branch `code-rework`.** Stop after every task without committing, so the project owner can review. Commit after they approve, then start the next task. Don't merge or push without being asked.
- The owner's own edits are in a git stash named "Owner's examples before the code rework". Tasks 1, 2 and 7 build them in by hand: the decorators, the metrics without the endpoint check, and the separator in the `.http` file. Don't apply or drop the stash.
- Commit only the files a task names, with its ticked boxes in this file. `.claude/` stays uncommitted. Commits are by Nibour only: no co-author line and no mention of AI.
- **No test calls a real API or waits for real time, and no shop is called during development.**
- Warnings fail the build. After each task all tests pass.
- Packages are the latest stable versions, no previews. Those released with .NET stay on 10.x.
- Each task updates the documents its change makes wrong.
- Run this first in every shell: `export DOTNET_ROOT=~/.dotnet PATH=~/.dotnet:$PATH`. All tests: `dotnet test --solution ShopApiAggregator.slnx`. One project: `dotnet test --project tests/<project>`.

### Library behaviour, checked on 2026-12-31

- Registering the gateways three times with `AddSingleton` throws a circular dependency exception. Factories that ask for `ISourceGateway` hang, because each gets itself. Scrutor's `Decorate` works.
- `HybridCache` also caches `null`. The gateways inside the cache must therefore throw, or a shop that fails once would have no offers for 10 minutes.
- `HybridCache` needs no wrapper around our data. A cached search costs about 44 µs for reading the copy.
- Refit throws `ApiException` for error answers and unreadable JSON, and wraps everything else. `GetBaseException()` finds the original.
- Refit works without a `JsonSerializerContext` if the options have `TypeInfoResolver = new DefaultJsonTypeInfoResolver()`.
- `AddRefitGeneratedClient<T>()` registers a Refit interface so that it can be injected. The older `AddRefitClient<T>()` needs another package, for reflection.
- Refit asks for a base address even if every request brings its complete address with `[Url]`.
- Refit sets the network handler of its clients itself and ignores one from `ConfigureHttpClientDefaults`. Tests must replace it with `PostConfigureAll<HttpClientFactoryOptions>`, or they would call the real shops.
- `ConfigureHttpClientDefaults` also applies to the export of metrics over HTTP, which our request limit would then cut off. The shared handlers are therefore added to each client of a source.
- A singleton that takes a Refit client would keep the same HTTP client forever, so everything that takes one is transient.
- The standard resilience handler checks its own settings at startup, but retries `429` unless told otherwise. Its circuit breaker needs 100 requests in 30 seconds, so with our limit it never opens.
- A list of settings silently leaves out entries it can't read, unless `ErrorOnUnknownConfiguration` is set. The section may then contain only what its class knows. That rules it out as a default: two classes read `Cache`, and `Http` also contains `Http:Resilience`.
- Annotations inside a list are only checked if the property that holds the list has `[ValidateEnumeratedItems]`.
- On a record, validation attributes need the target `property:`. Without it, the OpenAPI document fails with an `InvalidCastException`.
- .NET reads `99,90` as 9990, because it takes the comma for a thousands separator.
- `Microsoft.IdentityModel.JsonWebTokens` brings a version of `Microsoft.Bcl.Cryptography` with a known vulnerability, which fails the build. The safe version must be referenced in the same project.

## Review Focus

1. **`minPrice=99,90`** must give `400`, not a search from 9990. Task 7.
2. **A shop that fails once** must be asked again after its pause, not be cached as empty. Task 1.
3. **A misspelled key or unknown kind in `ShopCatalog:Shops`** must stop the start and name the setting, not make the shop disappear. Task 5.
4. **The same refresh token sent twice at the same moment** must work once and end the login. Task 9.
5. **`docker compose up` without a `.env` file** must start. Today it passes an empty signing key, which would now be refused. Task 2.

## Where things are afterwards

| Project | Folder | Contains |
|---|---|---|
| Domain | `Offers` | `Offer` (needs a price above zero), `OfferQuery` (combines, converts, filters, sorts), `OfferSort`, `PricedOffer`, `Shop`, `ShopKind` |
| | `Statistics` | `ApiRequest`, `ApiStatistics` (adds a request, calculates the averages), the buckets and `AnomalyRule` |
| Application | `Offers`, `Currencies` | `OfferSearch`, `CurrencyCatalog` |
| | `Sources` | `ISourceGateway`, `IShopRepository`, `IShopConnector`, `IExchangeRateSource` |
| | `Statistics` | `StatisticsRecorder`, `StatisticsReport`, `AnomalyMonitor`, `IStatisticsStore`, their settings |
| | `Auth` | `LoginService`, `Login`, `LoginTokens`, `ILoginStore`, `IAccessTokenIssuer`, `AuthSettings` |
| | `Settings` | `ISettings`, `AddSettings<T>()`, `[Positive]` |
| | `Logging` | `LogTemplates` |
| Infrastructure | `Sources` | The five gateways, `SourceMetrics` |
| | `Http` | What the HTTP clients of all sources share: the handlers and `SourceJson` |
| | `Shops`, `Currencies` | One connector for each shop system, `ShopRepository` and its settings, Frankfurter |
| | `Statistics`, `Auth` | The stores in memory, `AnomalyService`, `JwtIssuer` |
| Api | One folder per feature | Endpoints, requests, answers and a mapper |

---

### Task 1: Gateway decorators (points 1, 6, 7, 8, 12)

First, because everything else uses the gateways. The owner's example is in the stash (see Global Constraints).

**Files** (in `src/ShopApiAggregator.Infrastructure/`):
- Modify: `Sources/CachedSourceGateway.cs`, `Sources/SourceGatewayRegistration.cs`, `Sources/SourceMetrics.cs`, `ShopApiAggregator.Infrastructure.csproj`, `README.md`
- Modify in the root: `Directory.Packages.props`, `CLAUDE.md`
- Create: `Sources/SourceGateway.cs`, `Sources/PausingSourceGateway.cs`, `Sources/MetricsSavingGateway.cs`, `Sources/FallbackSourceGateway.cs`
- Delete: `Sources/CachedValue.cs`, `Sources/CacheClock.cs`, `Sources/SourceOutcome.cs`, `Sources/SourcePause.cs`, `Sources/SourcePausedException.cs`
- Test, in `tests/ShopApiAggregator.Infrastructure.Tests/Sources/`: rename `CachedSourceGatewayTests.cs` to `SourceGatewayTests.cs`, create `PausingSourceGatewayTests.cs`, modify `PassThroughCache.cs`, delete `SourcePauseTests.cs`

**Interfaces:**
- Consumes: `ISourceGateway`, unchanged.
- Produces: `SourceMetrics.Count(string source, string result)`, and these gateways from the inside out, all `internal sealed`:

| Class | Does |
|---|---|
| `SourceGateway()` | Calls `fetch` |
| `PausingSourceGateway(ISourceGateway gateway, IOptions<HttpSettings> settings, TimeProvider time, ILogger<PausingSourceGateway> logger)` | Throws `InvalidOperationException` with `{source} is paused.` during a pause. A failure starts a pause, is logged with `LogSourceFailed` and thrown on. |
| `CachedSourceGateway(ISourceGateway gateway, HybridCache cache)` | As in the owner's example |
| `MetricsSavingGateway(ISourceGateway gateway, SourceMetrics metrics)` | Counts `fetched` after `fetch` succeeded, `cached` if it never ran, `unavailable` after a failure, which it throws on |
| `FallbackSourceGateway(ISourceGateway gateway)` | Turns a failure into `null`, unless the caller has left |

- [x] **Step 1: Write `PausingSourceGatewayTests`** around a `SourceGateway`, with default settings and a `FakeTimeProvider`. The source fails with an `ApiException` for `429`:

  | Test | `Retry-After` | Pause in seconds |
  |---|---|---|
  | `GetAsync_NoRetryAfter_PausesForOneMinute` | none | 60 |
  | `GetAsync_RetryAfterSeconds_PausesThatLongUpToOneHour` | 300; 3,600; 7,200; 0 | 300; 3,600; 3,600; 60 |
  | `GetAsync_RetryAfterDate_PausesUntilThenUpToOneHour` | 120; 7,200; 0; −120 from now | 120; 3,600; 60; 60 |

  ```csharp
  clock.Advance(expected - TimeSpan.FromSeconds(1));
  await Assert.That(() => SucceedAsync("Shop")).Throws<InvalidOperationException>().WithMessageContaining("Shop is paused");
  clock.Advance(TimeSpan.FromSeconds(1));
  await Assert.That(await SucceedAsync("Shop")).IsEqualTo("value");
  ```

  Add `GetAsync_OtherSourcePaused_StillWorks`, and `GetAsync_ShorterPauseWhilePaused_KeepsTheLongerOne`: a call that started earlier fails without a header during a pause of 5 minutes, and after 4 more minutes the source is still paused.
- [x] **Step 2: Adapt `SourceGatewayTests`.** Only these change, all others prove that the behaviour stays:
  - `GetAsync_RealData_IsCached` compares the contents, because the cache now returns a copy.
  - `GetAsync_LifetimePassed_FetchesAgain` becomes `GetAsync_Lifetime_IsPassedToTheCache`. `PassThroughCache` gets a property `Options` with the last options, and `Expiration` and `LocalCacheExpiration` must both be the lifetime. Obeying them is the library's job.
  - `GetAsync_FetchCancelledByCaller_DoesNotPause` uses `PausingSourceGateway` directly and shows that the next call works.
- [x] **Step 3: Run** `dotnet build tests/ShopApiAggregator.Infrastructure.Tests`. Expected: FAIL, `PausingSourceGateway` doesn't exist.
- [x] **Step 4: Implement the gateways.** The caller leaving and our own limit start no pause:

  ```csharp
  catch (Exception exception) when (
      !cancellationToken.IsCancellationRequested && exception.GetBaseException() is not RequestLimitReachedException)
  ```

  A pause lasts as long as `Retry-After` asks if that is above zero, else `DefaultPause`, and never longer than `MaxPause`. The ends are in a `ConcurrentDictionary<string, DateTimeOffset>`, where `AddOrUpdate` keeps the later one.
- [x] **Step 5: Register them** in `AddSourceGateway`:

  ```csharp
  services.AddSingleton<ISourceGateway, SourceGateway>();
  services.Decorate<ISourceGateway, PausingSourceGateway>();
  services.Decorate<ISourceGateway, CachedSourceGateway>();
  services.Decorate<ISourceGateway, MetricsSavingGateway>();
  services.Decorate<ISourceGateway, FallbackSourceGateway>();
  ```

- [x] **Step 6: Run** the Infrastructure tests. Expected: PASS, including `GetAsync_FailureThenPauseEnds_FetchesAgain` (Review Focus 2). All other tests pass too.
- [x] **Step 7: Change `CLAUDE.md`.** Under "Comments", replace the two bullets that start with "If the explanation is about one statement" and "For logic inside lambdas" with: "If the explanation is about one statement, put it in the `<remarks>` of the member. Extract a private method only when it is used more than once or has a meaning of its own, never just to have a place for a comment."
- [x] **Step 8: Update the README of Infrastructure:** the row `Sources`, step 1 of the list, and "Start reading at" name the five gateways and their order.
- [x] **Step 9: Stop for the review.** Then commit: `Split the source gateway into decorators`

### Task 2: Settings (points 3, 5, 7, 11)

Most settings are already checked by annotations. This task removes the other checks, so that only one way is left. The shops follow in Task 5, because their connectors have to change first.

**Files:**
- Modify: `src/ShopApiAggregator.Application/Settings/SettingsRegistration.cs`, `src/ShopApiAggregator.Infrastructure/{Http/HttpSettings,Http/SourceHttpClientRegistration,Statistics/StatisticsRegistration}.cs`
- Modify in `src/ShopApiAggregator.Api/`: `Auth/{AuthSettings,AuthRegistration,TokenIssuer}.cs`, `Telemetry/MetricsRegistration.cs`, `ConfigureServices.cs`, `appsettings.Development.json`
- Modify in the root: `compose.yaml`, `.env.sample`
- Delete: `src/ShopApiAggregator.Api/Auth/SigningKeyProvider.cs`
- Test: adapt `SettingsRegistrationTests`, `SourceHttpClientRegistrationTests`, `StatisticsRegistrationTests`, `AuthTests`, `MetricsTests`
- Docs: `README.md`, spec

**Interfaces:**
- Produces:

```csharp
static IServiceCollection AddSettings<TSettings>(this IServiceCollection services) // returned a builder for other checks
    where TSettings : class, ISettings
static IServiceCollection AddMetricsExport(this IServiceCollection services)       // had the configuration as second parameter
```

- [x] **Step 1: Change the tests:**

  | Test | Change |
  |---|---|
  | `AddSettings_AttributeOrAddedRuleBroken_FailsAtStartup` | Becomes `AddSettings_AnnotationViolated_FailsAtStartup`, only with `0` |
  | `AddSourceHttp_InvalidSetting_…` | Zero for `AttemptTimeout` and `TotalTimeout` gives `must be above zero`. The cases `00:00:13` (twice), `00:00:00.005` and `20` go. |
  | `AddRequestStatistics_InvalidSetting_…` | The case `201` goes |
  | `Start_ProductionWithoutKeyOrUser_Fails` | No `SigningKey`: `The SigningKey field is required`. One of 31 characters: `minimum length of '32'` |
  | `Start_WrongSetting_Fails` | `SigningKey` = `too short`: `minimum length of '32'`. New, an empty one: `The SigningKey field is required` |
  | `AddMetricsExport_NoEndpoint_…`, `AddMetricsExport_IncompleteEndpoint_…` | Go, because the check they test goes |

  `MetricsTests` call `AddMetricsExport()` without the configuration.
- [x] **Step 2: Run** `dotnet build tests/ShopApiAggregator.Api.Tests`. Expected: FAIL, `AddMetricsExport` needs an argument.
- [x] **Step 3: Remove the checks.** Every `.Validate(…)` goes, with its helper methods and constants. `HttpSettings.AttemptTimeout` and `TotalTimeout` get `[Positive]`. Polly checks the rest itself, until Task 4 at the first request and from then on at startup.
- [x] **Step 4: Make the signing key a normal setting.** `AuthSettings.SigningKey` gets `[Required]` and `[MinLength(32)]`. `TokenIssuer` and the check of the tokens create their `SymmetricSecurityKey` from it. `appsettings.Development.json` gets `"SigningKey": "only-for-development-0123456789abcdef"`, and `compose.yaml` uses the same text as default: `Auth__SigningKey: ${AUTH_SIGNING_KEY:-only-for-development-0123456789abcdef}`.
- [x] **Step 5: Change the metrics** as in the owner's stash: the check of the endpoint goes. `DescribeApplication` moves into `AddMetricsExport`, whose documentation says that metrics go to `http://localhost:4317` unless `OTEL_EXPORTER_OTLP_ENDPOINT` names another address.
- [x] **Step 6: Run** all tests. Expected: PASS. Then `docker compose config | grep SigningKey` without a `.env` file, expected: the key above (Review Focus 5).
- [x] **Step 7: Update the documents.** README: the row `Auth:SigningKey`, the paragraph "Outside Development", the known limit about tokens after a restart, and the paragraph about metrics. `.env.sample` and spec: Development uses a fixed key that everyone can read, so it must be replaced wherever others can reach the application. Spec: "only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set".
- [x] **Step 8: Stop for the review.** Then commit: `Check settings only through annotations`

### Task 3: Statistics (points 2, 6, 7, 8, 12, 13)

Today the store in memory also holds the rules, so another kind of storage would have to repeat them. Afterwards it only loads and saves.

**Files:**
- Domain: create `Statistics/ApiRequest.cs`; modify `Statistics/ApiStatistics.cs`, `Statistics/BucketStatistics.cs`
- Application: create `Statistics/StatisticsRecorder.cs`, `Statistics/StatisticsReport.cs`; modify `Statistics/IStatisticsStore.cs`, `ApplicationRegistration.cs`, the project file (package `Microsoft.Extensions.Logging.Abstractions` 10.0.16)
- Move from Infrastructure to the same folder in Application: `Statistics/AnomalyMonitor.cs`, `Statistics/AnomalySettings.cs`, `Statistics/StatisticsSettings.cs`, `Logging/LogTemplates.cs`
- Infrastructure: modify `Statistics/InMemoryStatisticsStore.cs`, `Statistics/AnomalyService.cs`, `Statistics/StatisticsRegistration.cs`, `Http/StatisticsHandler.cs`, `Http/SourceHttpClientRegistration.cs`; delete `Statistics/ApiRecorder.cs`, `Statistics/RunningAverage.cs`, `Http/SourceName.cs`
- Api: modify `Statistics/StatisticsEndpoints.cs`
- Test: create `ApiStatisticsTests` (Domain), `StatisticsRecorderTests` and `StatisticsReportTests` (Application), `StatisticsHandlerTests` (Infrastructure); move `AnomalyMonitorTests` to Application; rewrite `InMemoryStatisticsStoreTests`; move the settings cases of `StatisticsRegistrationTests` to `ApplicationRegistrationTests` and delete the file; adapt `AnomalyServiceTests`, `TestSourceClient`, `SourceHttpClientTests`
- Docs: `README.md`, the design, and the READMEs of Domain, Application, Infrastructure and `tests/`

**Interfaces:**
- Produces:

```csharp
// Domain
public sealed record ApiRequest(DateTimeOffset EndedAt, TimeSpan Duration, bool Failed);
public sealed record BucketStatistics(PerformanceBucket Bucket, long Requests = 0, TimeSpan TotalDuration = default);
    double? AverageResponseTimeMs
public sealed record ApiStatistics(string Name);
    IReadOnlyList<BucketStatistics> Buckets          // one for each PerformanceBucket, in its order
    long FailedRequests
    ImmutableQueue<ApiRequest> RecentRequests
    long TotalRequests, double? AverageResponseTimeMs // calculated from the buckets
    ApiStatistics Add(ApiRequest request, BucketLimits limits, TimeSpan window)
    PerformanceWindow GetWindow(DateTimeOffset since)
// Application
public interface IStatisticsStore
    Task<IReadOnlyList<ApiStatistics>> GetAllAsync(CancellationToken cancellationToken)
    Task UpdateAsync(string api, Func<ApiStatistics, ApiStatistics> change, CancellationToken cancellationToken)
public sealed class StatisticsRecorder(
    IStatisticsStore store, IOptions<StatisticsSettings> limits, IOptions<AnomalySettings> anomalies, TimeProvider time)
    Task RecordAsync(string api, TimeSpan duration, bool failed, CancellationToken cancellationToken)
public sealed class StatisticsReport(
    IStatisticsStore store, IEnumerable<IShopConnector> connectors, IExchangeRateSource rates)
    Task<IReadOnlyList<ApiStatistics>> GetAsync(CancellationToken cancellationToken)
public sealed class AnomalyMonitor(
    IStatisticsStore store, IOptions<AnomalySettings> settings, TimeProvider time, ILogger<AnomalyMonitor> logger)
    Task CheckAsync(CancellationToken cancellationToken)
```

- [x] **Step 1: Write `ApiStatisticsTests`,** with limits of 100 and 200 ms and a window of 5 minutes:
  - `Add_MixedDurations_FillsBucketsAndTotals`: 50, 150 and a failed 400 ms give 3 requests, 1 failure, an average of 200, and one request in each bucket.
  - `Constructor_NoRequests_HasEmptyBucketsAndNoAverages`: three empty buckets, averages `null`, and the window `new PerformanceWindow(null, null, 0)`.
  - `Add_OldRequests_StayInTheTotalsOnly`: 100 ms, then 300 ms six minutes later, leave one recent request and the window `(200, 300, 1)`.
  - `GetWindow_AllRequestsOld_HasNoRecentAverage`: `(100, null, 0)`.
  - `Add_RequestExactlyAsOldAsTheWindow_IsStillRecent` and `Add_SameBucketTwice_AveragesTheBucket`.
- [x] **Step 2: Write the other tests.**
  - `StatisticsRecorderTests.RecordAsync_LimitsAndWindowInSettings_AreUsed`: with limits of 500 and 900 ms and a window of 1 minute, a failed 400 ms and, two minutes later, 1,000 ms give the buckets 1, 0, 1, one failure and one recent request.
  - `StatisticsReportTests.GetAsync_SomeApisNeverCalled_ListsThemAllInOrder`: the shops in the order of the settings, then the exchange rates.
  - `InMemoryStatisticsStoreTests`: `UpdateAsync_TwoApis_KeepsThemApart`, and `UpdateAsync_ManyThreads_LosesNothing` with 8 writers of 10,000 requests each, every second one failed: 80,000 requests and 40,000 failures.
  - `AnomalyMonitorTests` keep their cases, but get their numbers from `ApiStatistics` instead of `PerformanceWindow`. New is `CheckAsync_SlowRequestsOlderThanTheWindow_NoLongerCount`, because the monitor now applies the window itself.
  - `StatisticsHandlerTests.SendAsync_RequestTimedOut_RecordsWithoutTheCancelledToken`: after a timeout the token of the request is cancelled, and a database would save nothing with it.
  - `ApplicationRegistrationTests` get `AddApplication_NoStatisticsSettings_UsesDefaults`. The five wrong values from `AddRequestStatistics_InvalidSetting_…` and a `SlowAboveMs` of 0 join those of the cache in `AddApplication_LifetimeNotPositive_…`, which becomes `AddApplication_SettingNotPositive_FailsAtStartupNamingTheSetting`.
- [x] **Step 3: Run** `dotnet build tests/ShopApiAggregator.Domain.Tests`. Expected: FAIL, `ApiRequest` doesn't exist.
- [x] **Step 4: Implement.** `Add` removes recent requests that ended before `request.EndedAt - window`. The store is a `ConcurrentDictionary<string, ApiStatistics>` with `AddOrUpdate`. The interface documents that `change` may be called more than once, because a store can repeat it when two updates collide. `AnomalyService` calls `CheckAsync` in its timer loop, with the `try` inside the loop. `StatisticsHandler` calls the recorder. Both settings keep their annotations, `SlowAboveMs` gets `[Positive]` too, and `AddApplication` registers them with `AddSettings<T>()`. `AddRequestStatistics` also adds the background service, so `AddAnomalyCheck` goes.
- [x] **Step 5: Run** all tests. Expected: PASS. `StatisticsEndpointsTests` are unchanged and prove that the answer stays the same.
- [x] **Step 6: Update the documents:** the statistics rules are in Domain, recording and the anomaly check in Application, and only the store and the background service in Infrastructure.
- [x] **Step 7: Stop for the review.** Then commit: `Move the statistics rules out of the store`

### Task 4: HTTP and JSON (points 3, 6, 7, 8, 14)

**Files** (in `src/ShopApiAggregator.Infrastructure/`):
- Create: `Http/SourceJson.cs`, `Http/BufferingHandler.cs`
- Modify: `Http/SourceHttpClientRegistration.cs`, `Http/HttpSettings.cs`, `Http/StatisticsHandler.cs`, `Shops/ProductReader.cs`, `Shops/ShopRegistration.cs`, both connectors, the three Refit interfaces, `Currencies/ExchangeRateRegistration.cs`, `Currencies/Frankfurter/FrankfurterSource.cs`, `Sources/{PausingSourceGateway,SourceGatewayRegistration}.cs`, `InfrastructureRegistration.cs`, and `src/ShopApiAggregator.Api/appsettings.json`
- Packages: `Refit.HttpClientFactory` instead of `Refit` in `Directory.Packages.props`, in Infrastructure and in its tests
- Delete: `Http/RequestLimiter.cs`, `Http/RequestLimitHandler.cs`, `Http/RequestLimitReachedException.cs`, `Shops/Shopify/ShopifyJson.cs`, `Shops/WooCommerce/WooCommerceJson.cs`, `Currencies/Frankfurter/FrankfurterJson.cs`
- Test: adapt `Http/SourceHttpClientTests.cs`, `Http/StatisticsHandlerTests.cs`, `Http/TestSourceClient.cs`, `TestServices.cs` (becomes `TestSettings.cs`), `FakeClientFactory.cs` (becomes `FakeApi.cs`), `Shops/FakeShop.cs`, `Sources/ITestApi.cs`, `Http/SourceHttpClientRegistrationTests.cs`, the tests that use them, and `ApiFactory.cs` and `MetricsTests.cs` in the Api tests; delete `Http/RequestLimiterTests.cs`
- Docs: `README.md`, `src/ShopApiAggregator.Infrastructure/README.md`, the design

**Interfaces:**
- Consumes: `StatisticsRecorder.RecordAsync` from Task 3.
- Produces:

```csharp
internal static class SourceJson
    static JsonSerializerOptions CamelCase, SnakeCase // both reject missing and null values
static IServiceCollection AddSourceHttp(this IServiceCollection services)
static IHttpClientBuilder AddSourceHandlers(this IHttpClientBuilder client, IConfiguration configuration)
const string StatisticsHandler.Source // the option of a request that holds the name of its source
// Refit interfaces, to be injected
Task<ShopifySearchResponse> IShopifyApi.SearchProductsAsync( // IWooCommerceApi: the same, returns IReadOnlyList<JsonElement>
    [Url] string address, [Property(StatisticsHandler.Source)] string shop,
    [AliasAs("q")] string search, CancellationToken cancellationToken)
Task<IReadOnlyList<FrankfurterRate>> IFrankfurterApi.GetRatesAsync( // GetCurrenciesAsync: the same
    [Property(StatisticsHandler.Source)] string source, CancellationToken cancellationToken)
IReadOnlyList<Offer> ProductReader.ReadAll<TProduct>(
    string shop, IReadOnlyList<JsonElement> products, JsonSerializerOptions json, Func<TProduct, Offer> convert)
```

- `HttpSettings` keeps `RequestsPerMinute`, `DefaultPause` and `MaxPause`, all with `[Positive]`.

- [x] **Step 1: Adapt the tests.** Begin with `ApiFactory`: it replaces the network with `PostConfigureAll<HttpClientFactoryOptions>` and sets `Http:Resilience:Retry:Delay` instead of `Http:RetryDelay`. Run the Api tests without a network (`unshare -rn`) before going on.

  The 11 tests in `SourceHttpClientTests` keep their numbers and prove that retry, timeouts, limit and statistics behave as before. Only the exception changes to Polly's `RateLimiterRejectedException`, and the setting to `Http:Resilience:TotalRequestTimeout:Timeout`. `408` becomes a second case of the retry after a temporary error. New tests:

  | Test | Proves |
  |---|---|
  | `Send_LimitReachedForOneShop_OtherShopStillWorks` | With one request per minute, a second one to `shop.test` throws, and one to `other.test` gets `200` |
  | `SearchAsync_Products_NamesTheShopInTheRequest`, for both connectors | The statistics find the name of the shop. The Frankfurter tests check the same |
  | `SearchAsync_AddressWithPath_KeepsThePath`, for both connectors | `https://shop.test/en` and `https://shop.test/en/` both keep `/en` |
  | `MetricsTests.Export_OverHttp_HasNoRequestLimit` | With one request per minute, the client of the metrics exporter can still send two |

  `AddShops_ValidSettings_GivesEachShopItsOwnClient` goes, because the shops of one system share a client.

  `SourceHttpClientRegistrationTests` keep their three tests for the settings that are left. Two new cases in `AddSourceHttp_InvalidSetting_FailsAtStartupNamingTheSetting` show that the library checks its own settings at startup:

  | Setting | Value | The message contains |
  |---|---|---|
  | `Http:Resilience:AttemptTimeout:Timeout` | `00:00:13` | `Attempt Timeout: 13s` |
  | `Http:Resilience:TotalRequestTimeout:Timeout` | `20`, which means 20 days | `TotalRequestTimeout` |

- [x] **Step 2: Run** `dotnet build tests/ShopApiAggregator.Infrastructure.Tests`. Expected: FAIL, `StatisticsHandler.Source` doesn't exist.
- [x] **Step 3: Implement `AddSourceHandlers`.** The order of the handlers matters: limit and statistics come after the retry, so they see every attempt.

  ```csharp
  client.AddHttpMessageHandler<CallerTokenHandler>();
  client.AddStandardResilienceHandler(configuration.GetSection("Http:Resilience"))
      .Configure(options => options.Retry.ShouldHandle = attempt => ValueTask.FromResult(
          attempt.Outcome.Result?.StatusCode != HttpStatusCode.TooManyRequests
          && HttpClientResiliencePredicates.IsTransient(attempt.Outcome)))
      .SelectPipelineByAuthority();
  client.AddResilienceHandler("limit", (pipeline, context) => { /* SlidingWindowRateLimiter */ })
      .SelectPipelineByAuthority();
  client.AddHttpMessageHandler<StatisticsHandler>();
  client.AddHttpMessageHandler<BufferingHandler>();
  ```

  The limiter allows `context.GetOptions<HttpSettings>().RequestsPerMinute` in one minute with 60 segments, and is disposed in `context.OnPipelineDisposed`. `BufferingHandler` loads the whole body, which `StatisticsHandler` did so far.
- [x] **Step 4: Let Refit create the clients.** `AddShops` registers one for each shop system:

  ```csharp
  services.AddRefitGeneratedClient<IShopifyApi>(
          new RefitSettings(new SystemTextJsonContentSerializer(SourceJson.CamelCase)), nameof(ShopKind.Shopify))
      .ConfigureHttpClient(http => http.BaseAddress = NoAddress) // https://shop.invalid/, because Refit asks for one
      .AddSourceHandlers(configuration);
  ```

  `AddExchangeRates` does the same with `SourceJson.SnakeCase` and the address from `ExchangeRateSettings`. The connectors and `FrankfurterSource` take the interface in their constructor and are transient. The registrations of `TimeProvider.System` in Infrastructure go, because `AddApplication` has one. In `appsettings.json`:

  ```json
  "Http": {
    "RequestsPerMinute": 30,
    "DefaultPause": "00:01:00",
    "MaxPause": "01:00:00",
    "Resilience": {
      "AttemptTimeout": { "Timeout": "00:00:05" },
      "TotalRequestTimeout": { "Timeout": "00:00:12" },
      "Retry": {
        "MaxRetryAttempts": 1,
        "Delay": "00:00:00.500",
        "BackoffType": "Constant",
        "ShouldRetryAfterHeader": false
      }
    }
  }
  ```

- [x] **Step 5: Run** all tests. Expected: PASS.
- [x] **Step 6: Update the documents.** README: the three rows in the settings table, the retry of `408`, and the Refit interface under "Adding a shop". README of Infrastructure: the row `Http`, and that a new source gets the timeouts, retry, limit and statistics with `AddSourceHandlers`. Design: the retry of `408`.
- [x] **Step 7: Stop for the review.** Then commit: `Inject Refit clients and use the resilience library`

### Task 5: Shops (points 2, 4, 5, 8, 10)

Today every shop is a connector that is built by hand at startup. Afterwards a shop is data, and there is one connector for each shop system.

**Files:**
- Domain: modify `Offers/Shop.cs`; move `ShopKind.cs` from `Shops/` in Infrastructure to `Offers/`
- Application: create `Sources/IShopRepository.cs`; modify `Settings/SettingsRegistration.cs`, `Sources/IShopConnector.cs`, `Offers/OfferSearch.cs`, `Statistics/StatisticsReport.cs`
- Infrastructure: create `Shops/ShopCatalogSettings.cs`, `Shops/ShopRepository.cs`; modify `Shops/ShopSettings.cs`, `Shops/ShopRegistration.cs`, both connectors, `InfrastructureRegistration.cs`
- Api: modify `Shops/ShopEndpoints.cs`, `Offers/OfferRequestFilter.cs`, `appsettings.json`
- Test: rewrite `ShopRegistrationTests`; adapt `ShopifyConnectorTests`, `WooCommerceConnectorTests`, `InfrastructureRegistrationTests`, `OfferSearchTests`, `StatisticsReportTests`
- Docs: `README.md` (the settings table and "Adding a shop"), the READMEs of Domain, Application and Infrastructure, spec ("Settings are validated at startup")

**Interfaces:**
- Consumes: `IShopifyApi`, `IWooCommerceApi` and their registrations from Task 4.
- Produces:

```csharp
// Domain
public sealed record Shop(string Name, ShopKind Kind, Uri Website, string? Currency);
// Application
static IServiceCollection AddSettings<TSettings>(
    this IServiceCollection services, Action<BinderOptions>? configureBinder = null) // passed on to BindConfiguration
public interface IShopRepository
    Task<IReadOnlyList<Shop>> GetAllAsync(CancellationToken cancellationToken)
public interface IShopConnector
    ShopKind Kind { get; }
    Task<IReadOnlyList<Offer>> SearchAsync(Shop shop, string search, CancellationToken cancellationToken)
// Infrastructure
public sealed record ShopSettings(
    [property: Required] string Name,
    ShopKind Kind,
    [property: Url] Uri Address,
    [property: StringLength(3, MinimumLength = 3)] string? Currency = null);
public sealed record ShopCatalogSettings : ISettings // section "ShopCatalog"
    [MinLength(1), ValidateEnumeratedItems] IReadOnlyList<ShopSettings> Shops
internal sealed class ShopRepository(IOptions<ShopCatalogSettings> settings) : IShopRepository
```

- [x] **Step 1: Write the tests.** In `ShopRegistrationTests`, `AddShops_ShopsInSettings_AreAllAvailable` reads both shops through `IShopRepository`, and `AddShops_NoShops_StopsTheStart` expects a message with `Shops`. `AddShops_WrongShop_StopsTheStartNamingTheSetting` changes the second shop and runs `IStartupValidator` (Review Focus 3). It searches `exception.ToString()`, because .NET puts the path into an inner exception:

  | Setting | Value | Text |
  |---|---|---|
  | `Name`, `Kind`, `Address` | missing | `parameter 'Name' has no matching config`, and so on |
  | `Kind` | `Magento` | `ShopCatalog:Shops:1:Kind` |
  | `Address` | `https://` | `ShopCatalog:Shops:1:Address` |
  | `Adress`, `Curency` (misspelled) | any | `Adress`, `Curency` |
  | `Name` | empty | `The Name field is required` |
  | `Address` | `second.test`, `htps://second.test/` | `The Address field is not a valid` |
  | `Currency` | empty, `Rupees` | `The field Currency must be a string with a minimum length of 3` |

  `ShopifyConnectorTests.SearchAsync_NoCurrencyInTheSettings_ThrowsNamingTheShop` expects an `InvalidOperationException` with `Shop needs a currency`. `InfrastructureRegistrationTests` also check that there is a connector for every `ShopKind`. In `OfferSearchTests`, `SearchAsync_ShopsOfTwoSystems_UsesTheConnectorOfEach` has one shop of each system, and each connector only knows its own.
- [x] **Step 2: Run** `dotnet build tests/ShopApiAggregator.Infrastructure.Tests`. Expected: FAIL, `IShopRepository` doesn't exist.
- [x] **Step 3: Implement.** `AddShops(this IServiceCollection services, IConfiguration configuration)` keeps the two Refit clients and has no logic left:

  ```csharp
  services.AddSettings<ShopCatalogSettings>(binder => binder.ErrorOnUnknownConfiguration = true);
  services.AddSingleton<IShopRepository, ShopRepository>();
  services.AddSingleton<ProductReader>();
  services.AddTransient<IShopConnector, ShopifyConnector>();
  services.AddTransient<IShopConnector, WooCommerceConnector>();
  ```

  In `appsettings.json`, the list moves into its section: `"ShopCatalog": { "Shops": [ … ] }`. `OfferSearch` picks the connector whose `Kind` is that of the shop. In both connectors, `ToOffer` and its helpers move into `SearchAsync`, which is then the only method. `StatisticsReport` and the two Api classes use `IShopRepository`.
- [x] **Step 4: Run** all tests. Expected: PASS.
- [x] **Step 5: Update the documents.** README: `Shops` becomes `ShopCatalog:Shops`, and the last step of "Adding a shop" becomes: register the connector in `ShopRegistration.AddShops`. Spec: settings are checked by annotations at startup, and a shop that is incomplete or can't be read stops the application with a message that names the setting.
- [x] **Step 6: Stop for the review.** Then commit: `Read the shops like all other settings`

### Task 6: Search rules in Domain (points 2, 5, 6, 7)

**Files:**
- Domain: create `Offers/OfferQuery.cs`; modify `Offers/Offer.cs`; move `OfferSort.cs` from Application
- Application: modify `Offers/OfferSearch.cs`, `Currencies/CurrencyCatalog.cs`; delete `Offers/OfferQuery.cs`, `Offers/SearchText.cs`
- Infrastructure: modify `Shops/ProductReader.cs`, `Currencies/Frankfurter/FrankfurterSource.cs`, both connectors
- Test: create `OfferQueryTests` and `OfferTests` (Domain); adapt `OfferSearchTests`, `CurrencyCatalogTests`, `FrankfurterSourceTests` and the connector tests; delete `SearchTextTests`
- Docs: the READMEs of Domain, Application and `tests/`, and the table "Projects" in `README.md`

**Interfaces:**
- Consumes: `IShopRepository` and `IShopConnector` from Task 5.
- Produces: `OfferQuery` in Domain with the same parameters as today and `IReadOnlyList<PricedOffer> Apply(IEnumerable<IReadOnlyList<Offer>> offersByShop, ExchangeRates rates)`.

- [x] **Step 1: Move the seven tests about rules** from `OfferSearchTests` to `OfferQueryTests`, as `Apply_…` instead of `SearchAsync_…` and without fakes: `CategoryGiven_MatchesPartOfText`, `PriceRange_IsInclusiveInChosenCurrency`, `OnePriceLimit_DropsUnconvertedOffers`, `InStockGiven_KeepsMatching`, `Relevance_InterleavesShops`, `SortByPrice_PutsMissingPricesLast`, `SortByName_IgnoresCase`. Their data and expected results stay. Write `OfferTests.Constructor_NoPrice_Throws` for prices of 0 and −1, expecting an `ArgumentOutOfRangeException`.
- [x] **Step 2: Adapt the other tests.** In `CurrencyCatalogTests`, every code is accepted while the list is unavailable, because Task 7 checks the length of the code, and `eur` needs no list either. The cases for lower-case currency codes from shops and Frankfurter go: the real APIs send upper case, and `ExchangeRates` ignores case.
- [x] **Step 3: Run** `dotnet build tests/ShopApiAggregator.Domain.Tests`. Expected: FAIL, `OfferQuery` doesn't exist.
- [x] **Step 4: Implement.** `OfferQuery` turns its currency into upper case once. `OfferSearch` only asks the shops and the exchange rates and returns `query.Apply(…)`; it cleans up the search text itself. `ProductReader` skips and logs a product that `Offer` refuses, and still throws a `JsonException` if there are products but none can be read. A product without a price can be read, so it doesn't count for that.
- [x] **Step 5: Run** all tests. Expected: PASS.
- [x] **Step 6: Update the documents:** combining, filtering and sorting are Domain's.
- [x] **Step 7: Stop for the review.** Then commit: `Move the search rules to the domain`

### Task 7: Request checks by .NET (points 5, 7)

**Files:**
- Create: `src/ShopApiAggregator.Api/BadRequestHandler.cs`
- Modify: `src/ShopApiAggregator.Api/Offers/OfferRequest.cs`, `src/ShopApiAggregator.Api/Offers/OfferRequestFilter.cs`, `src/ShopApiAggregator.Api/ConfigureServices.cs`, `src/ShopApiAggregator.Api/ShopApiAggregator.Api.http`
- Test: `tests/ShopApiAggregator.Api.Tests/OfferEndpointsTests.cs`
- Docs: `README.md`, `src/ShopApiAggregator.Api/README.md`, spec

**Interfaces:**
- Consumes: `IShopRepository` (Task 5), `CurrencyCatalog.IsAcceptedAsync(string code, CancellationToken cancellationToken)`.
- Produces: `OfferRequest` as a record with the parameters `string Search`, `string? Shop`, `string? Category`, `string Currency`, `decimal? MinPrice`, `decimal? MaxPrice`, `bool? InStock`, `OfferSort SortBy`, `ListSortDirection SortOrder`, all with a default except `Search`.

- [x] **Step 1: Replace the tests for wrong input.** In `Search_InvalidInput_NamesTheParameter`, `errors` contains exactly this parameter, and no shop is called:

  | Parameters | In `errors` | The text contains |
  |---|---|---|
  | `search=` | `search` | `required` |
  | `search=a` | `search` | `minimum length of 2` |
  | `search=rtx&shop=nope` | `shop` | `Computer Lounge, EliteHubs, Kryptronix` |
  | `search=rtx&minPrice=-1`, the same with `maxPrice` | `minPrice`, `maxPrice` | `negative` |
  | `search=rtx&minPrice=5&maxPrice=1` | `minPrice` | `maxPrice` |
  | `search=rtx&minPrice=99,90` | `minPrice` | `99.90` |
  | `search=rtx&currency=ZZZ` | `currency` | `/api/v1/currencies` |
  | `search=rtx&currency=Euro` | `currency` | `length of 3` |

  In `Search_UnreadableInput_NamesTheParameterInTheDetail`, `detail` contains the name, and no external API is called: `shop=elitehubs` without a search (`Search`), `sortBy=nope` (`SortBy`), `sortOrder=nope` (`SortOrder`), `minPrice=abc` (`MinPrice`), `maxPrice=` (`MaxPrice`), `inStock=maybe` (`InStock`).

  `Search_SeveralErrors_ReportsThemTogetherWithoutAnyRequest` sends `search=a&minPrice=-1&maxPrice=-1&currency=ZZZ` and expects `search`, `minPrice` and `maxPrice`. `Search_EmptyOptionalParameters_AreIgnored` goes.
- [x] **Step 2: Run** the Api tests. Expected: FAIL in nine cases: `search=`, `search=a` and `currency=Euro` of the first test, and all six of the second.
- [x] **Step 3: Implement `OfferRequest`.** Every parameter follows this pattern, and `Validate` compares the two prices:

  ```csharp
  [property: FromQuery(Name = "minPrice"), Range(0, double.MaxValue, ErrorMessage = "minPrice must not be negative.")]
  [property: Description("The lowest price, in the chosen currency.")]
  decimal? MinPrice = null,
  ```

  `Search` has `[Required, StringLength(100, MinimumLength = 2)]` and `Currency` `[StringLength(3, MinimumLength = 3)]`.
- [x] **Step 4: Implement the rest.** `OfferRequestFilter` keeps the three checks .NET can't do: unknown shop, a comma in a price, and, only if nothing else is wrong, an unknown currency. `BadRequestHandler(IProblemDetailsService problems) : IExceptionHandler` answers a `BadHttpRequestException` with its status and its message in `detail`, and leaves every other exception alone. In `ConfigureServices`:

  ```csharp
  services.AddValidation();
  services.AddProblemDetails();
  services.AddExceptionHandler<BadRequestHandler>();
  services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
  ```

  `DictionaryKeyPolicy = JsonNamingPolicy.CamelCase` in the JSON options makes the names in `errors` those of the parameters.
- [x] **Step 5: Run** all tests. Expected: PASS, including those for the OpenAPI document.
- [x] **Step 6: Update the documents.** README: the error example, the sentence about empty parameters, and that values that can't be read are reported alone. Spec: the bullet about `400`, and the length of `search`. In the `.http` file, "Several mistakes at once" becomes `search=a&minPrice=-1&maxPrice=-1`, and the separator `###` from the owner's stash is added.
- [x] **Step 7: Stop for the review.** Then commit: `Let .NET check the search parameters`

### Task 8: Mappers (point 9)

**Files** (in `src/ShopApiAggregator.Api/`):
- Create: `Offers/OfferMapper.cs`, `Statistics/StatisticsMapper.cs`, `Shops/ShopMapper.cs`, `Currencies/CurrencyMapper.cs`
- Modify: `Offers/{OfferRequest,OfferResponse,OfferEndpoints}.cs`, `Statistics/{ApiStatisticsResponse,BucketResponse,StatisticsEndpoints}.cs`, `Shops/ShopEndpoints.cs`, `Currencies/CurrencyEndpoints.cs`, the project file, and `Directory.Packages.props` in the root
- Docs: `README.md` in the same folder

**Interfaces:**
- Consumes: `OfferQuery` (Task 6), `OfferRequest` (Task 7), `ApiStatistics` (Task 3).
- Produces: extension methods in `internal static partial` classes:

```csharp
OfferQuery ToQuery(this OfferRequest request)
IReadOnlyList<OfferResponse> ToResponse(this IReadOnlyList<PricedOffer> offers)
IReadOnlyList<ApiStatisticsResponse> ToResponse(this IReadOnlyList<ApiStatistics> statistics)
IReadOnlyList<ShopResponse> ToResponse(this IReadOnlyList<Shop> shops)
IReadOnlyList<CurrencyResponse> ToResponse(this IReadOnlyList<Currency> currencies)
```

- [x] **Step 1: Run** the Api tests. Expected: PASS. They compare whole answers, including the exact JSON of an offer, so they stay unchanged and no new test is needed.
- [x] **Step 2: Implement.** Add Mapperly with `PrivateAssets="all" ExcludeAssets="runtime"`. Every mapper has `[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]`, so a field of an answer that nothing fills fails the build. Not mapped by name:
  - `OfferResponse`: `[MapNestedProperties(nameof(PricedOffer.Offer))]`
  - `OfferQuery.Descending` from `SortOrder`, through a method that turns a `ListSortDirection` into a `bool`
  - `BucketResponse.Name` from `Bucket`
  - response times, rounded to one decimal by a method `double Round(double milliseconds)`

  All `From` methods and `OfferRequest.ToQuery` go.
- [x] **Step 3: Run** all tests. Expected: PASS.
- [x] **Step 4: Update the README of Api:** each feature folder also has its mapper.
- [x] **Step 5: Stop for the review.** Then commit: `Map the answers with Mapperly`

### Task 9: Login (points 2, 6, 7, 12, 13)

**Files:**
- Application: create `Auth/LoginService.cs`, `Auth/Login.cs`, `Auth/LoginTokens.cs`, `Auth/ILoginStore.cs`, `Auth/IAccessTokenIssuer.cs`; move `AuthSettings.cs` from Api to `Auth/`; modify `ApplicationRegistration.cs`
- Infrastructure: create `Auth/InMemoryLoginStore.cs`, `Auth/JwtIssuer.cs`; modify `InfrastructureRegistration.cs` and the project file
- Api: create `Auth/TokenMapper.cs`; modify `Auth/AuthEndpoints.cs`, `Auth/AuthRegistration.cs`, `ConfigureServices.cs`, the project file; delete `Auth/TokenIssuer.cs`, `Auth/RefreshTokenStore.cs`
- Root: `Directory.Packages.props`
- Test: create `LoginServiceTests` (Application) and `InMemoryLoginStoreTests` (Infrastructure); adapt `ApplicationRegistrationTests`, `InfrastructureRegistrationTests`; delete `RefreshTokenStoreTests`
- Docs: `README.md`, all READMEs in `src/`, spec

**Interfaces:**
- Produces:

```csharp
public sealed record Login(Guid Id, byte[] SecretHash, DateTimeOffset ExpiresAt);
public sealed record LoginTokens(string AccessToken, TimeSpan ExpiresIn, string RefreshToken);
public interface ILoginStore
    Task AddAsync(Login login, CancellationToken cancellationToken)
    Task<Login?> FindAsync(Guid id, CancellationToken cancellationToken)
    Task<bool> TryReplaceAsync(Login current, Login renewed, CancellationToken cancellationToken)
    Task RemoveAsync(Guid id, CancellationToken cancellationToken)
public interface IAccessTokenIssuer
    string Create(string username)
public sealed class LoginService(
    ILoginStore logins, IAccessTokenIssuer accessTokens, IOptions<AuthSettings> settings, TimeProvider time)
    Task<LoginTokens?> LogInAsync(string? username, string? password, CancellationToken cancellationToken)
    Task<LoginTokens?> RefreshAsync(string? refreshToken, CancellationToken cancellationToken)
static IServiceCollection AddAccessTokenCheck(this IServiceCollection services) // instead of AddJwtLogin
```

- [ ] **Step 1: Write `LoginServiceTests`** with a store in a `Dictionary`, a `FakeTimeProvider` and a lifetime of 7 days. They take over the cases of `RefreshTokenStoreTests`:
  - `RefreshAsync_NewestToken_ReturnsANewOneEachTime`: three different tokens.
  - `RefreshAsync_UsedToken_EndsOnlyThatLogin`: the used and the newest token give `null`, another login still works.
  - `RefreshAsync_JustBeforeTheEnd_StartsAFullLifetimeAgain` and `RefreshAsync_AtTheEnd_ReturnsNull`.
  - `RefreshAsync_UnknownToken_ReturnsNull`: `null`, an empty text, `abc`, `not a token!`, `a.b.c`, and 32 zeros followed by `.abc`.
- [ ] **Step 2: Write `InMemoryLoginStoreTests`.**
  - `TryReplaceAsync_LoginChangedMeanwhile_KeepsTheChange`: replacing the first version works once, and a second attempt with it returns `false`.
  - `AddAsync_OtherLoginExpired_ForgetsIt`.
  - `RefreshAsync_SameTokenAtTheSameTime_WorksOnceAndEndsTheLogin` (Review Focus 4): 200 rounds, each with 20 simultaneous calls through `LoginService`. Exactly one gets tokens, and its refresh token doesn't work afterwards.
- [ ] **Step 3: Adapt the registration tests.** `AddApplication` now registers `AuthSettings` as well, so `ApplicationRegistrationTests` and `InfrastructureRegistrationTests` need a user, a password and a key for the startup check. `AuthTests` stay unchanged and prove that the login behaves as before.
- [ ] **Step 4: Run** `dotnet build tests/ShopApiAggregator.Application.Tests`. Expected: FAIL, `LoginService` doesn't exist.
- [ ] **Step 5: Implement `LoginService`.** A refresh token is `{id:N}.{secret}`, with a random secret of 64 hexadecimal digits, of which only the SHA-256 hash is stored. The order in `RefreshAsync` matters:
  1. Unreadable or unknown: `null`.
  2. Not expired, right secret, and `TryReplaceAsync` succeeds: the new tokens.
  3. Anything else: remove the login and return `null`. This is what ends a login whose token was used twice, also at the same moment.

  `LogInAsync` always compares both texts, as hashes and with `CryptographicOperations.FixedTimeEquals`, as today.
- [ ] **Step 6: Implement the rest.** `InMemoryLoginStore(TimeProvider time)` uses a `ConcurrentDictionary<Guid, Login>`, replaces with `TryUpdate`, and forgets expired logins in `AddAsync`. `JwtIssuer(IOptions<AuthSettings> settings, TimeProvider time)` creates the same token as today. `TokenMapper` fills `TokenType` with `"Bearer"` and turns the lifetime into seconds. Add `Microsoft.IdentityModel.JsonWebTokens` 8.19.2 to Infrastructure, and move `Microsoft.Bcl.Cryptography` there from Api.
- [ ] **Step 7: Run** all tests. Expected: PASS.
- [ ] **Step 8: Update the documents:** the login is in Application, its store and the creation of access tokens in Infrastructure, and only the endpoints and the check of the tokens in Api. This concerns the diagram and the table "Projects" in `README.md`, the READMEs in `src/`, and the list of projects in the spec.
- [ ] **Step 9: Stop for the review.** Then commit: `Move the login out of the API project`

### Task 10: Final check

**Files:** whatever the checks find, and `docs/superpowers/plans/2026-12-30-shop-offers-aggregator.md` (one line at the top: the code was reworked afterwards, with a link to this plan).

- [ ] **Step 1: Search the code** for what should be gone. Expected: one result, the address of Frankfurter in `ExchangeRateRegistration`.

  ```bash
  grep -rnE 'JsonSerializerContext|lock \(|new Lock|GetRequiredService|\.Validate\(|\bFrom\(|null!' src --include=*.cs
  ```

- [ ] **Step 2: Check every private method in `src/`** against the rule under Global Constraints, and every class against point 6.
- [ ] **Step 3: Read all documents against the code.** This finds the names that no longer exist, expected: no result.

  ```bash
  grep -nE 'SigningKeyProvider|\bTokenIssuer|RefreshTokenStore|CachedValue|RequestLimiter|CreateConnector|Http:(AttemptTimeout|TotalTimeout|RetryDelay)' README.md src/*/README.md tests/README.md docs/superpowers/specs/*.md .env.sample compose.yaml
  ```

- [ ] **Step 4: Run all tests three times.** Expected: PASS, each in about 2 seconds. While preparing this plan, one run took 12 seconds. The cause is probably `MetricsTests`: on a busy computer, its flush can wait up to 10 seconds for an exporter without a collector.
- [ ] **Step 5: Start the application** in Development and try everything that calls no shop: log in, refresh twice with the same token (`200`, then `401`), `/shops`, `/statistics`, and the offers with `search=a` and with `minPrice=abc` (`400`, and no error in the log).
- [ ] **Step 6: Stop for the review.** Then commit: `Bring the documents up to date`
