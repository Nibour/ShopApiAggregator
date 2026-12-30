# ShopApiAggregator.Infrastructure

Everything that talks to the external APIs: the shops, the exchange rates, and the cache, retries, pauses, limits and statistics they share.

**References:** [Application](../ShopApiAggregator.Application/README.md), whose interfaces it implements, and through it Domain. The main packages are Refit, HybridCache and Microsoft's HTTP resilience.

| Folder | Contains |
|---|---|
| `Shops` | One connector for each shop system (`Shopify`, `WooCommerce`), and the registration of the shops from the settings |
| `Currencies` | Frankfurter, the source of the exchange rates |
| `Sources` | `CachedSourceGateway`: the cache, the pause after a failure, and the `source_results` metric |
| `Http` | The HTTP client that every source uses |
| `Statistics` | The statistics in memory, and the background check for slow APIs |
| `Logging` | `LogTemplates`, with all log messages of the application |

A request to an external API passes these steps, in this order:

1. **Gateway:** uses the cache, or stops if the API is paused.
2. **Timeouts and retry:** 5 seconds per attempt, 12 seconds in total, and one retry.
3. **Request limit:** at most 30 requests per minute to each API.
4. **Statistics:** measures every attempt that is really sent.

The numbers are the defaults and can be changed in the [settings](../../README.md#settings). A new source gets all four steps without extra code. [Adding a shop](../../README.md#adding-a-shop) explains how.

`AddInfrastructure()` registers everything.

**Start reading at** [CachedSourceGateway.cs](Sources/CachedSourceGateway.cs) and [SourceHttpClientRegistration.cs](Http/SourceHttpClientRegistration.cs).

[Back to the main README](../../README.md)
