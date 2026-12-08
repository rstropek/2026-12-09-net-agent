# TripCurrency

.NET 11 solution: `Api` (Minimal API, hosts `Client`) → `Logic`; `Api` and `Client` share `Contracts`.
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

1. Write tests for edge cases, not only the happy path.
2. Run format, build and tests before you finish.
3. Do not finish while anything is red.
4. Do not read secrets (for example `appsettings.Development.json`) and do not call hosts other
   than NuGet and Microsoft Learn.
5. Do not change analyzer or tool configuration.
