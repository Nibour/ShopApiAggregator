# ShopApiAggregator.Application

What the application does: it searches the shops, knows which currencies can be chosen, keeps track of how the external APIs perform, and logs users in. The rules it follows are in Domain. It also defines the interfaces it needs from the outside world, without knowing how they work.

**References:** [Domain](../ShopApiAggregator.Domain/README.md), and three Microsoft packages, for settings and logging.

| Folder | Contains |
|---|---|
| `Offers` | `OfferSearch`, the heart of the application: asks the shops and the exchange rates at the same time, and passes the answers to `OfferQuery` in Domain |
| `Currencies` | `CurrencyCatalog`, the currencies that can be chosen |
| `Sources` | The interfaces for the external APIs, and how long their data is kept |
| `Statistics` | `StatisticsRecorder` records each request to an external API, `StatisticsReport` lists the results, and `AnomalyMonitor` logs when an API becomes unusually slow |
| `Auth` | `LoginService` checks a login or a refresh token, and hands out new tokens |
| `Logging` | `LogTemplates`, with all log messages of the application |

These interfaces are implemented in [Infrastructure](../ShopApiAggregator.Infrastructure/README.md):

| Interface | Purpose |
|---|---|
| `IShopRepository` | Knows the shops |
| `IShopConnector` | Searches the shops of one system, such as Shopify |
| `IExchangeRateSource` | Gets the exchange rates and currencies |
| `ISourceGateway` | The single way to get data from an external API: from the cache if possible, and not while the API is paused |
| `IStatisticsStore` | Loads and saves the statistics, without knowing how they are calculated |
| `IRefreshTokenStore` | Remembers the hashes of the refresh tokens that can still be used |
| `IAccessTokenIssuer` | Creates the access tokens |

`AddApplication()` registers everything. `Settings/` holds what all projects use for their settings: `AddSettings<T>()` reads a section and checks it at startup, and the attribute `[Positive]` checks numbers and times.

**Start reading at** [OfferSearch.cs](Offers/OfferSearch.cs).

[Back to the main README](../../README.md)
