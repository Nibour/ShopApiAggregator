# Shop Offers Aggregator: Design

Date: 2026-12-30
Status: approved on 2026-12-30

## Intent

Build the service described in the assignment `API_Aggregator_Assignment_II.docx`: an ASP.NET Core API that queries several external APIs at the same time and returns one combined result.

A caller searches for a product and gets one list of offers from several real hardware shops, with every price also shown in a currency the caller chooses, so the offers can be compared.

The code, tests and documentation matter as much as the features.

### How the assignment is covered

| Assignment asks for | Covered in |
|---|---|
| ASP.NET Core service | Solution structure |
| Easy integration of new APIs | Adding a source |
| At least three external APIs, called at the same time | Sources (three shops and Frankfurter), Calling the sources |
| One endpoint for the combined data | `GET /api/v1/offers` |
| Filtering and sorting, "e.g. date, relevance, category" | Filters by shop, category, price and stock. Sorts by relevance, price and name. Date is left out because we use no product date from the shops. |
| Error handling, transient failures, fallback | Timeouts and retries, Pausing a failing source, Caching. The fallback is to answer with what we have: cached results, and the offers of the shops that work. |
| Unit tests | Testing |
| Documentation of endpoints, formats and setup | Documentation |
| Caching | Caching |
| Parallelism | Calling the sources |
| Request statistics with performance buckets, in memory | `GET /api/v1/statistics`, Statistics |
| Optional: JWT bearer authentication | `POST /api/v1/auth/token`, `POST /api/v1/auth/refresh` |
| Optional: background check that logs anomalies | Anomaly check |
| Solution in a GitHub or similar repository | [github.com/Nibour/ShopApiAggregator](https://github.com/Nibour/ShopApiAggregator) |

## Goals

1. Search three shops and one exchange rate API in parallel, through one endpoint.
2. Filter and sort the combined offers.
3. Keep answering when a source is slow, down or rate limiting us. A shop that can't be reached simply adds no offers.
4. Send the shops as few requests as possible.
5. Report request statistics per external API.
6. Make adding a shop a small, obvious change.
7. Let callers look up which shops and currencies they can use.
8. Require a JWT for every endpoint except the two that hand out tokens.
9. Log a warning when an external API becomes unusually slow.
10. Publish OpenTelemetry metrics for anyone who wants to collect them.
11. Provide unit tests and a README good enough for a reviewer to run everything without help.

## Non-goals

- Customer orders, carts or purchases. The shops only expose products for sale.
- A database. Cache and statistics live in memory and are lost on restart, which the assignment allows.
- Paging through a shop's whole catalogue.
- User management. JWT login uses one configured demo user.
- Feature flags and OpenTelemetry traces. The matching parts of `CLAUDE.md` apply only if these are added later.
- Streaming offers to the caller as each shop answers. It could become a separate endpoint later.
- A user interface of our own. The [Scalar](https://scalar.com) page at `/scalar`, added after the implementation, only shows the API for trying it out, and only in Development.

## Anti-goals

The project fails, even if it technically works, if:

- running it or its tests floods the shops and gets us blocked;
- one broken shop breaks the whole answer;
- adding a second Shopify shop requires new code.

## Constraints

- `CLAUDE.md` defines how code is written. Its rules apply to everything here.
- .NET 10, as pinned in `global.json`.
- **Few live requests.** Automated tests never call a real API. During development, use saved responses and send a single live request only when it is really needed.
- Responses from all four APIs (Frankfurter's in the v2 format) were saved on 2026-12-30 and are the basis for the connectors and test samples. The Kryptronix one is cut off after 7 complete products, which is enough. If they are lost, one live request per source replaces them.
- **Shopify currency is an assumption.** The saved prices fit NZD and INR, but Shopify shops can show other currencies to visitors from other countries, and the response doesn't say which one was used. We have only seen answers from one location. The README lists this as a known limit.
- The shop endpoints are public and need no key, but they belong to other people. They can change, slow down or block us at any time.

## Approaches

| Approach | For | Against |
|---|---|---|
| One project with a folder per feature | Least structure, quick to read, a new kind of API is one new folder | Nothing but discipline keeps the folders independent |
| **Clean Architecture in four projects (picked)** | The compiler enforces the boundaries, and the layout is familiar to .NET reviewers | More structure than a small service needs, and a new kind of API touches more than one project |

The project owner picked Clean Architecture. The first approach was the author's recommendation.

Loading shop data on a schedule was ruled out: callers can search for anything, so it can't be loaded in advance, and it would send the shops many more requests.

### Libraries

| Decision | Considered | Reason |
|---|---|---|
| **Refit** for the external APIs, returning normal lists | Plain `HttpClient`; Refit with `IAsyncEnumerable` | Refit turns each API into a short interface. Reading as a stream gains little: a shop returns about 10 products, all of them are needed for caching and sorting, and Shopify nests its list inside an object while Refit streams top-level arrays. |
| **Microsoft's `HybridCache`** | FusionCache; `IMemoryCache` | It merges identical searches made at the same moment into one request, which `IMemoryCache` doesn't. FusionCache's main extra, returning expired results when a source fails, isn't wanted. |
| **OpenTelemetry metrics alongside the statistics endpoint** | Only one of the two | The assignment wants statistics kept in memory and returned by the API, while OpenTelemetry sends numbers to an outside tool. |

## Solution structure

```
src/
  ShopApiAggregator.Domain/          offers, exchange rates and statistics, with their rules
  ShopApiAggregator.Application/     use cases including the login, and the interfaces they need
  ShopApiAggregator.Infrastructure/  shop and exchange rate connectors, caching, resilience,
                                     statistics store, anomaly background service, tokens
  ShopApiAggregator.Api/             endpoints, validation, check of the JWT, startup
tests/
  ShopApiAggregator.Domain.Tests/
  ShopApiAggregator.Application.Tests/
  ShopApiAggregator.Infrastructure.Tests/
  ShopApiAggregator.Api.Tests/             also holds the integration tests
```

References:

- Domain references nothing.
- Application references Domain.
- Infrastructure references Application.
- Api references Application, and Infrastructure only to register its services at startup.

The existing project `src/ShopApiAggregator` becomes `src/ShopApiAggregator.Api`. The solution file, `Dockerfile` and `compose.yaml` change to match. The sample weather endpoint is removed.

## Sources

| Source | Kind | Request | Currency |
|---|---|---|---|
| Computer Lounge | Shopify | `https://www.computerlounge.co.nz/search/suggest.json?q={search}&resources[type]=product&resources[limit]=10` | NZD, from settings |
| EliteHubs | Shopify | `https://elitehubs.com/search/suggest.json?q={search}&resources[type]=product&resources[limit]=10` | INR, from settings |
| Kryptronix | WooCommerce | `https://kryptronix.in/wp-json/wc/store/v1/products?search={search}&per_page=10` | in the response |
| Frankfurter | Exchange rates | `https://api.frankfurter.dev/v2/rates?base=EUR` | |
| Frankfurter | Currency list | `https://api.frankfurter.dev/v2/currencies` | |

Each shop returns at most 10 offers per search. The README states this limit.

### Shopify response

Products are in `resources.results.products`:

| Field | Example | Use |
|---|---|---|
| `title` | `ASUS Prime Geforce RTX 5070 12GB NVIDIA Graphic Card` | name |
| `type` | `Graphic Card` | category |
| `price` | `"114837.00"` (text) | price |
| `available` | `true` | stock |
| `url` | `/products/asus-prime...?_pos=1&_psq=...` | link: drop the query string and add the shop's address |

The response contains no currency, so each Shopify shop has one in its settings.

### WooCommerce response

The response is a list of products:

| Field | Example | Use |
|---|---|---|
| `name` | `Zotac RTX 5070 Solid OC 12GB GDDR7` | name, with HTML codes decoded |
| `categories[].name` | `Graphic Cards` | category: the first one, or empty if there are none |
| `prices.price` | `"7499000"` (text) | price, divided by 10 to the power of `currency_minor_unit` |
| `prices.currency_code` | `INR` | currency |
| `prices.currency_minor_unit` | `2` | so the price above is 74,990.00 |
| `is_in_stock` | `false` | stock |
| `permalink` | `https://kryptronix.in/product/...` | link |

### Exchange rates and currencies

`/v2/rates?base=EUR` returns every rate, as a list:

```json
[ { "date": "2026-12-29", "base": "EUR", "quote": "INR", "rate": 99.73 } ]
```

`/v2/currencies` returns a list of which we use three fields:

```json
[ { "iso_code": "NZD", "name": "New Zealand Dollar", "type": "currency" } ]
```

- We use v2 because v1 is deprecated and has only 30 currencies.
- The list also contains cryptocurrencies and metals. Only entries of type `currency` are offered, which was 161 on 2026-12-30.
- One request brings the rates for all currencies, so choosing another currency never causes a new one. The price is converted through EUR: price ÷ rate of the shop's currency × rate of the chosen currency.
- Converted prices are rounded to two decimals for every currency. A price already in the chosen currency stays as it is.

### Adding a source

- **Another Shopify or WooCommerce shop:** one new entry in settings. No code changes.
- **A new kind of shop:** a new `ShopKind`, and one connector in Infrastructure that implements the shop interface from Application, plus its registration.

Caching, resilience and statistics apply to a new shop automatically.

Settings are checked by annotations at startup. A shop that is incomplete, misspelled or can't be read stops the application with a message that names the setting. Three mistakes are not noticed there: two shops with the same name, which then show the same offers, a Shopify shop without a currency, which is logged at its first search, and `FastBelowMs` above `SlowAboveMs`, after which no request counts as average.

## Endpoints

All errors are `ProblemDetails`. Every endpoint has OpenAPI metadata.

### `GET /api/v1/offers` (JWT required)

| Parameter | Meaning |
|---|---|
| `search` | Required, 2 to 100 characters |
| `shop` | Only this shop. Upper and lower case don't matter. Other shops are not called. |
| `category` | Offers whose category contains this text, ignoring case and spaces around it |
| `currency` | Three-letter code of the currency to compare prices in, ignoring case. Default `EUR` |
| `minPrice`, `maxPrice` | Price range in the chosen currency, both inclusive |
| `inStock` | `true` or `false` |
| `sortBy` | `Relevance` (default), `Price` or `Name`, case-sensitive |
| `sortOrder` | `Ascending` (default) or `Descending`, case-sensitive |

Example answer for `search=rtx 5070&currency=USD`:

```json
{
  "offers": [
    {
      "shop": "EliteHubs",
      "name": "MSI GeForce RTX 5070 Shadow 2X OC 12GB Nvidia Graphic Card",
      "category": "Graphic Card",
      "price": 107618.00,
      "currency": "INR",
      "convertedPrice": 1151.93,
      "convertedCurrency": "USD",
      "inStock": true,
      "url": "https://elitehubs.com/products/..."
    }
  ]
}
```

Rules:

- **Category matches part of the text.** Shops name the same thing differently: "Nvidia GeForce Graphics Card", "Graphic Card" and "Graphic Cards". `category=graphic` finds all three without a mapping table to maintain.
- **Relevance** is each shop's own order, interleaved: every shop's first result, then every shop's second, and so on. `sortOrder` has no effect on it.
- `price` and `currency` are what the shop asks. `convertedPrice` and `convertedCurrency` are for comparing.
- Offers with no converted price come last when sorting by price, in either direction. They are left out when a price filter is used.
- The answer contains only offers. It doesn't say whether a shop was down or its results came from the cache, so an empty list can mean "nothing found" or "shop unavailable". The project owner chose this for simplicity. Failures are visible in the logs, statistics and metrics.
- The answer is `200` even if every shop is unavailable, with an empty list.
- `400` in three steps, each only if the one before found nothing:
  1. .NET can't read a value, such as `minPrice=abc` or `sortBy=nope`, or `search` is missing. Only the first is reported, with .NET's own message in `detail`.
  2. The annotations find a `search` or `currency` of the wrong length, or a negative price. All are reported by parameter in `errors`.
  3. Our own filter finds an unknown `shop` (the message lists the shops), a comma in a price, which .NET would read as a thousands separator, `minPrice` above `maxPrice`, or an unknown `currency` (the message points to `/api/v1/currencies`).
- The currency is checked against the currency list before any shop is called. If the list is unavailable, any three-letter code is accepted, and `convertedPrice` is `null` if we have no rate for it. `EUR` is always accepted.

### `GET /api/v1/shops` (JWT required)

The shops that can be searched, for use in the `shop` parameter. It comes from settings and calls no external API.

```json
{ "shops": [ { "name": "Computer Lounge", "website": "https://www.computerlounge.co.nz/" } ] }
```

### `GET /api/v1/currencies` (JWT required)

The currencies that can be used in the `currency` parameter, sorted by code.

```json
{
  "currencies": [ { "code": "NZD", "name": "New Zealand Dollar" } ]
}
```

If Frankfurter is unavailable and the list isn't in the cache, the answer is `503`.

### `GET /api/v1/statistics` (JWT required)

```json
{
  "apis": [
    {
      "name": "Computer Lounge",
      "totalRequests": 12,
      "failedRequests": 1,
      "averageResponseTimeMs": 412.5,
      "buckets": [
        { "name": "Fast", "requests": 0, "averageResponseTimeMs": null },
        { "name": "Average", "requests": 2, "averageResponseTimeMs": 171.0 },
        { "name": "Slow", "requests": 10, "averageResponseTimeMs": 460.8 }
      ]
    }
  ]
}
```

- Every configured source is listed, including those with no requests yet.
- The limits come from settings. The defaults are the assignment's: fast is under 100 ms, average is 100 to 200 ms inclusive, slow is over 200 ms. The README explains how to change them, because distant shops may rarely be fast.

### `POST /api/v1/auth/token` (public)

Takes `{ "username": "...", "password": "..." }` and returns `{ "accessToken": "...", "tokenType": "Bearer", "expiresIn": 900, "refreshToken": "..." }`, or `401` if the login is wrong.

- This lets a reviewer get a token with one request, including when running in Docker.
- The demo user, signing key, issuer, audience and lifetime come from settings.
- Outside Development, the application refuses to start without a configured signing key and user.
- In Development, the demo user and a fixed signing key are in `appsettings.Development.json`. Everyone can read that key, so it must be replaced wherever others can reach the application, which the README mentions.

### `POST /api/v1/auth/refresh` (public)

Takes `{ "refreshToken": "..." }` and returns the same as the login, or `401`.

- An access token works for 15 minutes and a refresh token for 7 days. Both are settings.
- Each refresh token works once and is replaced by a new one, which starts a full lifetime again.
- A used one is refused. It does not end the login of whoever holds the newest one, which keeps the store simple.
- The refresh tokens that can still be used are kept in memory, only as hashes. There is no database, so users have to log in again after a restart.

## Calling the sources

- The selected shops and the exchange rates are requested at the same time.
- One source failing never affects the others.
- For each source, these steps run in order, and the first that applies decides:
  1. The data is in the cache: use it. Nothing below matters.
  2. The source is paused: no request, no data from it.
  3. Our own request limit for the source is reached: no request, no data from it.
  4. Otherwise, call the source and cache the answer.
- When a caller disconnects, work that nobody else is waiting for is cancelled. This does not count as a source failure.

### Caching

Uses Microsoft's `HybridCache`, in memory only.

| Data | Kept for |
|---|---|
| Shop results, per shop and search | 10 minutes |
| Exchange rates | 6 hours |
| Currency list | 6 hours |

- After that time the data is gone and the source is asked again. There is no older backup copy; the project owner chose this for simplicity.
- Failures are never cached.
- Searches are compared after trimming, collapsing repeated spaces and ignoring case, so "RTX 5070" and " rtx  5070" share one entry.
- Identical searches arriving at the same moment cause one request per shop.
- Filters and sorting are applied after the cache, so changing them never causes a new request.
- An empty result is a valid answer and is cached.
- The cache has a size limit, so many different searches can't use up the memory.

### Timeouts and retries

Uses `Microsoft.Extensions.Http.Resilience`. Defaults, all configurable:

- 5 seconds per attempt and 12 seconds in total per source. Both cover the whole answer, including the body. This needs care: `HttpClient.Timeout` stops once the headers arrive with Refit, whose own limit for the body is 100 seconds.
- At most one retry, after a short random delay, for timeouts, connection errors and the answers `408` and `5xx`.
- **`429 Too Many Requests` is never retried.**

### Pausing a failing source

When a source still fails after its retry, or answers `429`, it is paused: no requests are sent to it, whatever the search.

- The pause lasts as long as the `Retry-After` header asks, up to one hour. Without the header, it lasts one minute.
- While a shop is paused, a search that isn't in the cache gets no offers from it.
- An answer we can't read counts as a failure. If one product in a list is broken, only that product is skipped, with a warning in the log.
- If there are no exchange rates, `convertedPrice` is `null` except for prices already in the chosen currency. With a price filter, all other offers are then left out.

### Limiting our own requests

A shop's own limit only shows once we have passed it and get a `429`. To stay below it, we also count the requests we send: at most 30 per minute to each source, across all callers and including retries. The limit is a setting. Caching alone isn't enough, because it only helps with repeated searches.

When our limit is reached, no request is sent, and the search gets no offers from that shop. This isn't a failure of the source, so it doesn't start a pause or count in the statistics.

## Statistics

- Measured in one HTTP handler that every request to a source passes through. A new shop is included without extra code. A new kind of source has to pass its name along with each request, or its requests are not counted.
- Each attempt that really leaves the application counts once, including retries. Cached answers and paused calls don't count.
- Timeouts, connection errors and non-success answers count as requests and as failures, and their time is included. The time covers the whole answer, including the body. Requests cancelled because the caller left are not counted.
- The store is safe for many simultaneous requests, and reading it returns a consistent picture for each source: the bucket counts always add up to the total.
- It keeps running totals, plus individual timings only for the anomaly window, so its memory use doesn't keep growing.
- It only loads and saves, through an asynchronous interface. The calculations are in Domain, so moving the statistics out of memory needs a new store and nothing else.

## Metrics

Separate from the statistics endpoint, which doesn't depend on them.

- The metrics .NET already provides for incoming and outgoing HTTP requests are collected.
- One metric is our own: `nibour.offers.source_results`, a counter with unit `{result}`. It counts how each source's data was obtained, using the tags `nibour.source.name` and `nibour.source.result`: `fetched` from the source, `cached`, or `unavailable`.
- They are exported with OTLP over gRPC, to `http://localhost:4317` or the address in `OTEL_EXPORTER_OTLP_ENDPOINT`. Nothing fails if no collector is there.
- `service.version` comes from `InformationalVersion`, as `CLAUDE.md` asks. GitVersion, which `CLAUDE.md` expects to compute it, isn't set up here, so it is the version .NET produces by default.

## Anomaly check

A background service runs every minute. For each source, it compares the average response time of the last 5 minutes with the average since startup. If the recent average is more than 50% higher, it logs a warning with the source, both averages and the number of recent requests.

- It needs at least 3 requests in the window. Caching means there may be few, and one slow request isn't a trend.
- It logs once when an anomaly starts, and once at information level when it ends, rather than every minute.
- An error in one check is logged and doesn't stop later checks.
- The interval, window, percentage and minimum are settings.

The comparison rule itself lives in Domain, so it can be tested without a background service.

## Build rules

- Only .NET's default compiler and analyzer rules apply. The project owner decided against StyleCop and the template's style files.
- Warnings fail the build.
- The compiler reports public members without XML documentation in `src/`, not in `tests/`. Only `LogTemplates` is excluded, because its messages explain themselves.
- The testing rules in `CLAUDE.md` rely on a `tests/Directory.Build.props`, which is added.

Package versions are the latest stable ones, with no previews. Packages released together with .NET stay on their 10.x versions, even though 11.x exists.

## Testing

TUnit, with NSubstitute for fakes, following the testing rules in `CLAUDE.md`. No test uses the network or waits for real time to pass: HTTP answers are faked and the clock is controlled by the test. Sample answers are shortened copies of real ones, stored with the tests.

**Unit tests**
- Each connector: normal, empty, broken and partly broken answers; price, currency and link conversion.
- Currency conversion: to and from EUR, between two other currencies, the same currency, and missing rates.
- The currency list leaves out cryptocurrencies and metals.
- Every filter, every sort, and offers with no converted price.
- Cache: reuse, expiry, failures not being cached, and equal searches sharing an entry.
- Retry on `408` and `5xx`, no retry on `429`, and the pause with and without `Retry-After`.
- The request limit: no request beyond it, and no pause or statistics entry because of it.
- Statistics: bucket limits, failures, and many simultaneous writes with correct totals.
- Anomaly rule: above, exactly at and below the limit, too few requests, and logging once.
- Refresh tokens: replacing, reuse, also at the same moment, expiry, and unknown tokens.

**Integration tests**, in `ShopApiAggregator.Api.Tests`, run the whole API with faked external APIs:
- a search across all sources, one shop down, and all shops down;
- `400` answers in `ProblemDetails` format;
- `401` without a token or with an invalid one, and the full login flow, including the refresh;
- the Scalar page and the OpenAPI document, which exist only in Development;
- the shop and currency lists, an unknown currency, and `503` when no currency list is available;
- statistics after a few searches;
- the source result metric.

## Documentation

The README covers:

- what the service does, with a diagram of the parts and how a search flows through them;
- running it with the .NET SDK and with Docker, including getting a token;
- every endpoint, with example requests and answers;
- every setting and its default;
- how to add a shop and a new kind of source;
- the decisions behind caching, pausing, statistics and anomalies, and the known limits.

`ShopApiAggregator.Api.http` contains a ready-made request for each case. `compose.yaml` runs the service in Development and publishes its port, so `docker compose up` is enough to try it.

## Left to the builder

- Names of types, files and settings, within `CLAUDE.md`.
- The code technique behind the pause and the request limit. Their behaviour is defined under "Calling the sources".
- The order of the work.
