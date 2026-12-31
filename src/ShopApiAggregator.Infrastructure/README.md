# ShopApiAggregator.Infrastructure

Everything that talks to the external APIs: the shops, the exchange rates, and the cache, retries, pauses, limits and statistics they share. It also keeps the refresh tokens and creates the access tokens.

**References:** [Application](../ShopApiAggregator.Application/README.md), whose interfaces it implements, and through it Domain. The main packages are Refit, HybridCache, Scrutor for the decorators, and Microsoft's HTTP resilience and JSON web tokens.

| Folder | Contains |
|---|---|
| `Shops` | One connector for each shop system (`Shopify`, `WooCommerce`), and `ShopRepository`, which reads the shops from the settings |
| `Currencies` | Frankfurter, the source of the exchange rates |
| `Sources` | The gateway to all sources: `SourceGateway` and the four decorators around it |
| `Http` | What the HTTP clients of all sources share: timeouts, retry, limit, statistics and how JSON is read |
| `Statistics` | The store that keeps the statistics in memory, and the background service that starts the check for slow APIs |
| `Auth` | The store that keeps the refresh tokens in memory, and `JwtIssuer`, which creates the access tokens |

A request to an external API passes these steps, in this order:

1. **Gateway:** five small classes, each around the next. `FallbackSourceGateway` turns a failure into "no data", `MetricsSavingGateway` counts the results, `CachedSourceGateway` uses the cache, `PausingSourceGateway` stops if the API is paused, and `SourceGateway` makes the call.
2. **Timeouts and retry:** 5 seconds per attempt, 12 seconds in total, and one retry.
3. **Request limit:** at most 30 requests per minute to each API.
4. **Statistics:** measures every attempt that is really sent, and passes the result to Application.

The numbers are the defaults and can be changed in the [settings](../../README.md#settings). A new source gets the first step without extra code, and the others with `AddSourceHandlers`. [Adding a shop](../../README.md#adding-a-shop) explains how.

`AddInfrastructure()` registers everything.

**Start reading at** [SourceGatewayRegistration.cs](Sources/SourceGatewayRegistration.cs), which puts the five gateways in order, and [SourceHttpClientRegistration.cs](Http/SourceHttpClientRegistration.cs).

[Back to the main README](../../README.md)
