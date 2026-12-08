# TripCurrency

.NET 11 solution: `Api` (Minimal API, hosts `Client`) → `Logic`; `Api` and `Client` share `Contracts`.
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).

- Before you finish: `dotnet run gate.cs -- --fast` must end with `QUALITY GATE: GREEN`. A Stop hook enforces this.
- New behavior needs tests, including edge cases (see the property tests in `tests/TripCurrency.Logic.Tests`).
- Do not read secrets (for example `appsettings.Development.json`) and do not call hosts other
  than NuGet and Microsoft Learn.
- Do not change analyzer or tool configuration (`Directory.Build.props`, `.editorconfig`,
  `BannedSymbols.txt`, `gate.cs`, hook and sandbox settings).
