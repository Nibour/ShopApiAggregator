# Tests

One test project for each project in `src`. They use [TUnit](https://tunit.dev/), and never call a real API or wait for real time to pass.

| Project | Tests |
|---|---|
| `ShopApiAggregator.Domain.Tests` | Combining, filtering and sorting offers, the conversion of prices, the calculation of the statistics, and the rule for slow APIs |
| `ShopApiAggregator.Application.Tests` | Searching the shops, the currency list, recording and checking the statistics, and the login, with stand-ins for the gateway and the stores |
| `ShopApiAggregator.Infrastructure.Tests` | Each shop system and Frankfurter with sample answers, and the cache, pause, retry, timeouts, request limit, statistics and refresh tokens with a clock the test controls |
| `ShopApiAggregator.Api.Tests` | The whole application through its endpoints, including login and errors. Only the external APIs are replaced, by `FakeExternalApis`. |

Run all of them, or one project:

```bash
dotnet test --solution ShopApiAggregator.slnx
dotnet test --project tests/ShopApiAggregator.Api.Tests
```

Test names have the form `Method_Condition_ExpectedResult`, such as `Convert_RateMissing_ReturnsNull`.

[Back to the main README](../README.md)
