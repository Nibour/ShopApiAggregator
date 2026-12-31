# ShopApiAggregator.Api

The part that users see, and the project to start: the endpoints, and the checks of their parameters and of the access token. The real work happens in Application.

**References:** [Application](../ShopApiAggregator.Application/README.md), and [Infrastructure](../ShopApiAggregator.Infrastructure/README.md) only to register it at startup and to export its metrics.

| Folder or file | Contains |
|---|---|
| `Offers`, `Shops`, `Currencies`, `Statistics` | One folder for each endpoint, with its requests and answers in `Dto`, and a mapper between them and Domain. [Mapperly](https://mapperly.riok.app/) writes the code of the mappers at build time. |
| `Auth` | The login and refresh endpoints with their requests and answers in `Dto`, the check of the access tokens, and the login in the OpenAPI document |
| `Telemetry` | The export of metrics |
| `Program.cs` | Starts the application, and sets the order in which a request is handled |
| `ConfigureServices.cs` | Registers the services of all projects |
| `BadRequestHandler.cs` | Names the parameter in the answer when a value can't be read |
| `ConfigureApp.cs` | Maps the endpoints, and the Scalar page at `/scalar` that is shown in Development |
| `appsettings.json` | All [settings](../../README.md#settings) except the username, password and signing key |
| `ShopApiAggregator.Api.http` | A ready-made request for every endpoint, filter and error |

- Every endpoint is under `/api/v1` and needs a token, except the two that hand out tokens. This is set once for the whole group in `ConfigureApp.cs`.
- .NET checks a search by the annotations in `OfferRequest`, before any shop is called. `OfferRequestFilter` adds what annotations can't express: unknown shops and currencies, prices with a comma, and a `minPrice` above `maxPrice`.

The endpoints are described in the [main README](../../README.md#endpoints).

**Start reading at** [Program.cs](Program.cs) and [OfferEndpoints.cs](Offers/OfferEndpoints.cs).

[Back to the main README](../../README.md)
