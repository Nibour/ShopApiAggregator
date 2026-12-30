# ShopApiAggregator.Api

The part that users see, and the project to start: the endpoints, the checks of their parameters, and the login. The real work happens in Application.

**References:** [Application](../ShopApiAggregator.Application/README.md), and [Infrastructure](../ShopApiAggregator.Infrastructure/README.md) only to register it at startup and to export its metrics.

| Folder or file | Contains |
|---|---|
| `Offers`, `Shops`, `Currencies`, `Statistics` | One folder for each endpoint, with its requests and answers |
| `Auth` | The login and refresh endpoints, the check of the tokens, and the login in the OpenAPI document |
| `Telemetry` | The export of metrics |
| `Program.cs` | Puts everything together, including the Scalar page at `/scalar` in Development |
| `appsettings.json` | All [settings](../../README.md#settings) except the username, password and signing key |
| `ShopApiAggregator.Api.http` | A ready-made request for every endpoint, filter and error |

- Every endpoint is under `/api/v1` and needs a token, except the two that hand out tokens. This is set once for the whole group in `Program.cs`.
- `OfferRequestFilter` checks a search before any shop is called, and reports all mistakes at once.

The endpoints are described in the [main README](../../README.md#endpoints).

**Start reading at** [Program.cs](Program.cs) and [OfferEndpoints.cs](Offers/OfferEndpoints.cs).

[Back to the main README](../../README.md)
