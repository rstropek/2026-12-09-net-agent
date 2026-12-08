# TripCurrency

Holiday-trip currency converter. `src/TripCurrency.Api` is a Minimal API under `/api` and hosts
the Blazor WebAssembly app in `src/TripCurrency.Client`. Tests are in `tests/`.
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).

## Commands

```sh
dotnet build TripCurrency.slnx
dotnet test --solution TripCurrency.slnx
dotnet format TripCurrency.slnx
dotnet run --project src/TripCurrency.Api    # http://localhost:5180
```

## Rules

1. Use `decimal` for money, never `double` or `float`.
2. Round money with `MidpointRounding.AwayFromZero` to the decimal places of the currency (JPY has none).
3. Never use `DateTime.Now` or `DateTime.UtcNow`. Inject `TimeProvider`.
4. Format and parse numbers with the invariant culture in the API.
5. Every warning suppression needs a written justification.
6. Business logic must not depend on ASP.NET Core. Keep it out of the endpoint lambdas.
7. Api and Client use the same contract types. Do not copy them.
8. Write tests for edge cases, not only the happy path.
9. Run format, build and tests before you finish.
10. Do not finish while anything is red.
11. Do not read secrets (for example `appsettings.Development.json`) and do not call hosts other
    than NuGet and Microsoft Learn.
12. Do not change analyzer or tool configuration.
