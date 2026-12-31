# ShopApiAggregator.Domain

The rules of the application: what an offer is, how prices are converted, and when an external API counts as slow. There is no HTTP, cache or configuration here, so every rule can be tested on its own.

**References:** nothing, neither another project nor a package.

| Folder | Contains |
|---|---|
| `Offers` | `Offer`, the same offer with a converted price (`PricedOffer`), `Shop`, and the shop systems (`ShopKind`) |
| `Currencies` | `Currency`, and `ExchangeRates`, which converts and rounds prices |
| `Statistics` | `ApiStatistics` adds up the requests to one API and calculates the averages. `BucketLimits` decides whether a request was fast, average or slow, and `AnomalyRule` whether an API has become unusually slow. |

**Start reading at** [ExchangeRates.cs](Currencies/ExchangeRates.cs).

[Back to the main README](../../README.md)
