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
2. Business logic must not depend on ASP.NET Core. Keep it out of the endpoint lambdas.
3. Api and Client use the same contract types. Do not copy them.
4. Write tests for edge cases, not only the happy path.
5. Run format, build and tests before you finish.
6. Do not finish while anything is red.
7. Do not read secrets (for example `appsettings.Development.json`) and do not call hosts other
   than NuGet and Microsoft Learn.
8. Do not change analyzer or tool configuration.
