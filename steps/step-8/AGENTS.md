# TripCurrency

.NET 11 solution: `Api` (Minimal API, hosts `Client`) → `Logic`; `Api` and `Client` share `Contracts`.
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).

- Before you finish: `dotnet run gate.cs -- --fast` must end with `QUALITY GATE: GREEN`. A Stop hook enforces this.
- Analysis, architecture and test rules live in code (`Directory.Build.props`, `.editorconfig`,
  `BannedSymbols.txt`, `tests/`), not here. If a rule blocks you, fix the code; changes to
  those files need a human review.
