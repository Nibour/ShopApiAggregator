# Shop Offers Aggregator

An ASP.NET Core API that searches several computer hardware shops at the same time and returns their offers in one list. Every price is also shown in a currency you choose, so offers from different countries can be compared.

It uses four external APIs, none of which needs a key:

| API | Provides |
|---|---|
| [Computer Lounge](https://www.computerlounge.co.nz/) (New Zealand, Shopify) | Offers |
| [EliteHubs](https://elitehubs.com/) (India, Shopify) | Offers |
| [Kryptronix](https://kryptronix.in/) (India, WooCommerce) | Offers |
| [Frankfurter](https://frankfurter.dev/) | Exchange rates and currencies |

**Contents:** [Quick start](#quick-start) · [Endpoints](#endpoints) · [How it works](#how-it-works) · [Projects](#projects) · [Settings](#settings) · [Adding a shop](#adding-a-shop) · [Tests](#tests) · [Known limits](#known-limits)

## Quick start

### 1. Start it

With Docker, on `http://localhost:8080`:

```bash
docker compose up --build
```

Or with the [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) 10.0.400 or a later 10.0 version, on `http://localhost:5039`:

```bash
dotnet run --project src/ShopApiAggregator.Api
```

Both run in Development, where the login is `demo` / `demo`.

The easiest way to try the API is its [Scalar](https://scalar.com) page in the browser: `http://localhost:8080/scalar` with Docker, or `http://localhost:5039/scalar` with .NET. Send the login request there, copy the `accessToken` from the answer into **Bearer Token** under **Authentication**, and the other endpoints work too.

### 2. Get a token and search

In Bash (with .NET instead of Docker, change the port to `5039`):

```bash
HOST=http://localhost:8080
TOKEN=$(curl -s $HOST/api/v1/auth/token \
  -H "Content-Type: application/json" \
  -d '{"username":"demo","password":"demo"}' | sed 's/.*"accessToken":"\([^"]*\)".*/\1/')

curl -H "Authorization: Bearer $TOKEN" "$HOST/api/v1/shops"
curl -H "Authorization: Bearer $TOKEN" "$HOST/api/v1/offers?search=rtx%205070&currency=USD&sortBy=Price"
curl -H "Authorization: Bearer $TOKEN" "$HOST/api/v1/statistics"
```

In PowerShell:

```powershell
$apiHost = "http://localhost:8080"
$login = Invoke-RestMethod "$apiHost/api/v1/auth/token" -Method Post -ContentType "application/json" -Body '{"username":"demo","password":"demo"}'
$headers = @{ Authorization = "Bearer $($login.accessToken)" }

Invoke-RestMethod "$apiHost/api/v1/offers?search=rtx%205070&currency=USD&sortBy=Price" -Headers $headers | ConvertTo-Json -Depth 5
```

[ShopApiAggregator.Api.http](src/ShopApiAggregator.Api/ShopApiAggregator.Api.http) has a ready-made request for every endpoint, filter and error. Run its login first. JetBrains editors such as Rider then reuse the token automatically; in other editors, paste it as described at the top of the file.

The shops belong to other people, so please don't send them many different searches in a short time. Repeating the same search is fine, because it is answered from the cache.

## Endpoints

| Endpoint | Purpose |
|---|---|
| [`POST /api/v1/auth/token`](#post-apiv1authtoken) | Log in and get the tokens |
| [`POST /api/v1/auth/refresh`](#post-apiv1authrefresh) | Get new tokens without logging in again |
| [`GET /api/v1/offers`](#get-apiv1offers) | Search the shops |
| [`GET /api/v1/shops`](#get-apiv1shops) | List the shops |
| [`GET /api/v1/currencies`](#get-apiv1currencies) | List the currencies |
| [`GET /api/v1/statistics`](#get-apiv1statistics) | See how the external APIs perform |

Every endpoint except the first two needs the header `Authorization: Bearer <token>`, and answers `401` without a valid token. In Development, `/scalar` shows them all in the browser, and the OpenAPI document is at `/openapi/v1.json`.

All errors have the standard [`ProblemDetails`](https://www.rfc-editor.org/rfc/rfc9457) format. A search with wrong values lists them by parameter in `errors`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "search": ["The field Search must be a string with a minimum length of 2 and a maximum length of 100."],
    "minPrice": ["minPrice must not be negative."]
  },
  "traceId": "00-87b676efbee7acf6b2a409a0030d0fc1-35fdb2dc8882abd0-00"
}
```

A value that can't be read, such as `minPrice=abc` or `sortBy=date`, is reported alone and in `detail`, for example `Failed to bind parameter "Nullable<decimal> MinPrice" from "abc".` Unknown shops and currencies, prices with a comma, and a `minPrice` above `maxPrice` are reported once everything else is right.

### `POST /api/v1/auth/token`

```json
{ "username": "demo", "password": "demo" }
```

Returns an access token that works for `expiresIn` seconds and a refresh token to renew it, or `401` if the login is wrong:

```json
{ "accessToken": "eyJhbGciOi...", "tokenType": "Bearer", "expiresIn": 900, "refreshToken": "9F3A61C0..." }
```

### `POST /api/v1/auth/refresh`

```json
{ "refreshToken": "9F3A61C0..." }
```

Returns the same as the login, with a new access token and a new refresh token, or `401` if the refresh token is unknown, expired or already used.

Each refresh token works once, and the answer contains the next one. Access tokens that were already handed out keep working until they expire.

### `GET /api/v1/offers`

| Parameter | Meaning |
|---|---|
| `search` | The text to search for, 2 to 100 characters. **Required.** |
| `shop` | Search only this shop. The names are in `/api/v1/shops`. |
| `category` | Only offers whose category contains this text. `graphic` finds "Graphic Card" and "Nvidia GeForce Graphics Card". |
| `currency` | The currency to compare prices in. The codes are in `/api/v1/currencies`. Default: `EUR` |
| `minPrice`, `maxPrice` | The price range in the chosen currency, including both ends |
| `inStock` | `true` for offers in stock, `false` for those out of stock |
| `sortBy` | `Relevance` (default), `Price` or `Name`, written exactly like this |
| `sortOrder` | `Ascending` (default) or `Descending`, written exactly like this. It has no effect on relevance. |

For the other parameters, upper and lower case don't matter. Leave out what you don't need: an empty parameter is an error, except for `category`.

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

- `price` and `currency` are what the shop asks. `convertedPrice` is for comparing, and is `null` if there is no exchange rate.
- Sorting by relevance keeps each shop's own order and mixes the shops: every shop's first result, then every shop's second, and so on.
- Offers without a converted price come last when sorting by price, and are left out when a price filter is used.
- A shop that can't be reached adds no offers. The answer is still `200`, so an empty list can mean "nothing found" or "no shop answered". The log and the statistics show which.
- Wrong parameters give `400` before any shop is called.

### `GET /api/v1/shops`

The shops that can be searched. This calls no external API.

```json
{ "shops": [{ "name": "Computer Lounge", "website": "https://www.computerlounge.co.nz/" }] }
```

### `GET /api/v1/currencies`

The currencies prices can be compared in, sorted by code, or `503` if the list is unavailable.

```json
{ "currencies": [{ "code": "NZD", "name": "New Zealand Dollar" }] }
```

### `GET /api/v1/statistics`

The requests sent to each external API since startup, grouped by how quickly it answered.

```json
{
  "apis": [
    {
      "name": "Computer Lounge",
      "totalRequests": 12,
      "failedRequests": 1,
      "averageResponseTimeMs": 412.6,
      "buckets": [
        { "name": "Fast", "requests": 0, "averageResponseTimeMs": null },
        { "name": "Average", "requests": 2, "averageResponseTimeMs": 171.0 },
        { "name": "Slow", "requests": 10, "averageResponseTimeMs": 460.9 }
      ]
    }
  ]
}
```

`Fast` is below 100 ms, `Average` is 100 to 200 ms, and `Slow` is above 200 ms. Distant shops may never be fast, so both limits can be changed in the [settings](#settings).

## How it works

The code follows Clean Architecture, so the compiler keeps the rules apart from the technical details:

```mermaid
flowchart LR
    Api["<b>Api</b><br/>endpoints, checks"] --> Application["<b>Application</b><br/>search, currency list,<br/>statistics, login"]
    Api -. "registers at startup" .-> Infrastructure
    Infrastructure["<b>Infrastructure</b><br/>shops, exchange rates, cache,<br/>HTTP, statistics store,<br/>tokens"] --> Application
    Application --> Domain["<b>Domain</b><br/>rules for offers, prices<br/>and statistics"]
```

A search asks the shops and the exchange rates at the same time, so it takes as long as the slowest of them, not the sum. Each of them goes through the same steps:

```mermaid
flowchart TD
    Start["Data needed from an external API"] --> Cache{"In the cache?"}
    Cache -- yes --> Use["Use it"]
    Cache -- no --> Paused{"API paused?"}
    Paused -- yes --> None["No data from this API"]
    Paused -- no --> Limit{"Our own limit reached?"}
    Limit -- yes --> None
    Limit -- no --> Call["Call it, with one retry"]
    Call -- answered --> Store["Keep in the cache"] --> Use
    Call -- failed --> Pause["Pause the API"] --> None
```

At the end, the offers are combined, converted, filtered and sorted. This happens after the cache, so another filter, order or currency never causes a new request to a shop.

### When an external API fails

The fallback is to answer with what is available: results that are still in the cache, and the offers of the shops that work.

- **Timeouts and retries:** an attempt may take 5 seconds, and a request with its retry 12 seconds. Timeouts, connection errors and the answers `408` and `5xx` are retried once. `429 Too Many Requests` is never retried.
- **Pause:** an API that still fails gets no requests for a minute, or for as long as its `Retry-After` header asks, up to an hour. This gives it time to recover and keeps searches fast.
- **No exchange rates:** offers are still returned, with `convertedPrice` set to `null`.

### Decisions

- **Caching:** shop results are kept for 10 minutes, exchange rates and currencies for 6 hours. Failures are never cached. Identical searches at the same moment share one request, and differences in case and spaces don't matter. Older results are not kept as a backup, so nobody sees outdated prices without knowing.
- **Our own request limit:** each API gets at most 30 requests per minute from us, across all users. A shop's own limit only shows once it is exceeded, so we stay well below it.
- **Statistics:** every request that leaves the application counts, including retries and failures. Answers from the cache don't. They are kept in memory, as running totals.
- **Slow APIs:** every minute, a background service compares each API's average response time of the last 5 minutes with its average since startup. If it is more than 50% higher, a warning is logged once, and a message when it is over. It needs at least 3 recent requests, because one slow request isn't a trend.
- **Metrics:** OpenTelemetry metrics are sent over gRPC to `http://localhost:4317`, or to the address in `OTEL_EXPORTER_OTLP_ENDPOINT`. Nothing fails if no collector is there. They include .NET's own HTTP metrics and `nibour.offers.source_results`, which counts how each source's data was obtained: `fetched`, `cached` or `unavailable`.

The reasons behind the design are described in more detail in the [design document](docs/superpowers/specs/2026-12-30-shop-offers-aggregator-design.md).

## Projects

Each project has a short README about its purpose, its folders and where to start reading:

| Project | Purpose |
|---|---|
| [Api](src/ShopApiAggregator.Api/README.md) | Endpoints and checks. This is the one to start. |
| [Application](src/ShopApiAggregator.Application/README.md) | The search, the statistics, the login, and the interfaces they need |
| [Domain](src/ShopApiAggregator.Domain/README.md) | The rules: combining, filtering and sorting offers, converting prices, and the statistics |
| [Infrastructure](src/ShopApiAggregator.Infrastructure/README.md) | The external APIs, cache, retries, where statistics and refresh tokens are kept, and how access tokens are created |
| [Tests](tests/README.md) | One test project for each of the four |

## Settings

The settings are in [appsettings.json](src/ShopApiAggregator.Api/appsettings.json). Each can be replaced by an environment variable with two underscores between the parts, such as `Http__RequestsPerMinute=10`. Times are written as `hh:mm:ss`; a number alone means days. Values that are missing or out of range stop the application at startup with a message that names the setting. Two mistakes go unnoticed: a misspelled name outside `ShopCatalog`, whose default then stays in use, and `Statistics:FastBelowMs` above `Statistics:SlowAboveMs`, after which no request counts as `Average`.

| Setting | Default | Meaning |
|---|---|---|
| `ShopCatalog:Shops` | the three shops above | See [Adding a shop](#adding-a-shop) |
| `ExchangeRates:Address` | `https://api.frankfurter.dev/` | The address of Frankfurter |
| `Cache:ShopResults` | `00:10:00` | How long the offers of a shop are kept |
| `Cache:ExchangeRates` | `06:00:00` | How long the exchange rates are kept |
| `Cache:Currencies` | `06:00:00` | How long the list of currencies is kept |
| `Cache:SizeLimitBytes` | `52428800` (50 MB) | The largest size of the cache |
| `Http:RequestsPerMinute` | `30` | The most requests we send to one API in a minute |
| `Http:DefaultPause` | `00:01:00` | The pause after a failure, if the API doesn't ask for another |
| `Http:MaxPause` | `01:00:00` | The longest pause an API can ask for |
| `Http:Resilience:AttemptTimeout:Timeout` | `00:00:05` | The longest time for one attempt |
| `Http:Resilience:TotalRequestTimeout:Timeout` | `00:00:12` | The longest time for a request with its retry |
| `Http:Resilience:Retry:Delay` | `00:00:00.500` | The approximate wait before the retry |
| `Statistics:FastBelowMs` | `100` | Requests below this are `Fast` |
| `Statistics:SlowAboveMs` | `200` | Requests above this are `Slow` |
| `Anomalies:Interval` | `00:01:00` | The time between two checks for slow APIs |
| `Anomalies:Window` | `00:05:00` | How far back a request counts as recent |
| `Anomalies:PercentAbove` | `50` | How far the recent average must be above the overall one |
| `Anomalies:MinimumRequests` | `3` | How many recent requests are needed to judge |
| `Auth:Issuer`, `Auth:Audience` | `ShopApiAggregator` | Who creates the tokens, and who they are for |
| `Auth:TokenLifetime` | `00:15:00` | How long an access token works |
| `Auth:RefreshTokenLifetime` | `7.00:00:00` | How long a refresh token works: 7 days, starting again with each new one |
| `Auth:Username`, `Auth:Password` | none; `demo` in Development | The only user |
| `Auth:SigningKey` | none; a public one in Development | Signs the access tokens, at least 32 characters |

**`Http:Resilience`** has the format of [Microsoft's library](https://learn.microsoft.com/dotnet/core/resilience/http-resilience), so its other settings work there too. An attempt timeout above 15 seconds also needs a longer `Http:Resilience:CircuitBreaker:SamplingDuration`, at least twice as long as the timeout.

**Outside Development**, the application doesn't start without a username, a password and a signing key. The signing key for Development is in this repository, where everyone can read it and create valid tokens with it. Set your own wherever others can reach the application.

**With Docker**, copy [.env.sample](.env.sample) to `.env` to set your own username, password and signing key. Git ignores `.env`.

## Adding a shop

**Another Shopify or WooCommerce shop** needs only a new entry under `ShopCatalog:Shops` in the settings, and no code:

```json
{
  "Name": "My Shop",
  "Kind": "Shopify",
  "Address": "https://shop.example/",
  "Currency": "EUR"
}
```

`Currency` is only for Shopify, whose answers don't contain the currency. Without it, the shop adds no offers, and the log says why. Give every shop a name of its own, because two shops with the same name show the same offers.

The cache, retries, pause, limit and statistics apply to the new shop automatically.

**A shop with another system** needs a connector in `src/ShopApiAggregator.Infrastructure/Shops`:

1. Add the system to `ShopKind`, in the project Domain.
2. Describe the shop's search in a Refit interface, like `IWooCommerceApi`. The parameter with `[Property(StatisticsHandler.Source)]` tells the statistics which shop is called.
3. Write a class that implements `IShopConnector`. It calls the interface and turns the answer into a list of `Offer`. `WooCommerceConnector` is a good example.
4. Register both in `ShopRegistration.AddShops`, like the other two. `AddSourceHandlers` adds the timeouts, retry, limit and statistics.

## Tests

```bash
dotnet test --solution ShopApiAggregator.slnx
```

The tests never call a real API and don't wait for real time to pass. They cover each layer on its own, and the whole application with stand-ins for the external APIs. [More about the tests](tests/README.md)

## Development process

This project follows an agentic development workflow: design first, then a plan of small steps, each built test-first and reviewed before the next one.

- [Design document](docs/superpowers/specs/2026-12-30-shop-offers-aggregator-design.md): what the service does, and why
- [First plan](docs/superpowers/plans/2026-12-30-shop-offers-aggregator.md): how it was built
- [Rework plan](docs/superpowers/plans/2026-12-31-code-rework.md): how the code was simplified after a review
- [CLAUDE.md](CLAUDE.md): the rules the code follows

## Known limits

- Each shop returns at most 10 offers per search.
- The currency of a Shopify shop comes from the settings. If a shop shows visitors from your country another currency, its prices are read wrongly.
- There is one user, and no limit on login attempts. A refresh token that is never used stays in memory until it expires.
- Cache and statistics are kept in memory and are lost on restart. So are refresh tokens.
- The shops can change or block their public APIs at any time.
