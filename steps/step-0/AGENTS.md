# TripCurrency

Holiday-trip currency converter. `src/TripCurrency.Api` is a Minimal API under `/api` and hosts
the Blazor WebAssembly app in `src/TripCurrency.Client`. Tests are in `tests/`.

## Commands

```sh
dotnet build
dotnet test
dotnet format
dotnet run --project src/TripCurrency.Api    # http://localhost:5180
```

## Rules

1. Use `decimal` for money, never `double` or `float`.
2. Round money with `MidpointRounding.AwayFromZero` to the decimal places of the currency (JPY has none).
3. Return errors as RFC 9457 Problem Details (`application/problem+json`).
4. Validate currency codes. An unknown code is a 400 with a helpful message, never a 500.
5. Never use `DateTime.Now` or `DateTime.UtcNow`. Inject `TimeProvider`.
6. Format and parse numbers with the invariant culture in the API.
7. Every warning suppression needs a written justification.
8. Business logic must not depend on ASP.NET Core. Keep it out of the endpoint lambdas.
9. Api and Client use the same contract types. Do not copy them.
10. Write tests for edge cases, not only the happy path.
11. Run format, build and tests before you finish.
12. Do not finish while anything is red.
13. Do not read secrets (for example `appsettings.Development.json`) and do not call hosts other
    than NuGet and Microsoft Learn.
14. Do not change analyzer or tool configuration.
