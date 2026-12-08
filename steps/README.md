# Steps

Every folder is a complete, working state of TripCurrency. `step-0` is the poor start,
`step-8` is the final harness. Each step adds one rung:

| Step | Rung | New in this folder |
|---|---|---|
| 0 | Poor start | One Api project with the logic in the endpoints, a Blazor client, one test, 14 prose rules in `AGENTS.md` |
| 1 | Types | `decimal`, `CurrencyCode`, C# 15 `union ConversionResult`, `TypedResults` with problem details |
| 2 | Analyzers | `Directory.Build.props`, `.editorconfig`, `BannedSymbols.txt`, custom analyzer TRIP001, `TimeProvider` |
| 3 | Architecture | Projects `Logic` and `Contracts`, ArchUnitNET tests, Central Package Management |
| 4 | Tests | Unit, API, property-based (CsCheck) and Playwright tests |
| 5 | One command | `gate.cs`, `/qa` skill |
| 6 | Stop hook | Hooks for Claude Code, Codex, Copilot and opencode |
| 7 | Sandbox and permissions | `.claude/settings.json` sandbox, `.codex/config.toml`, `opencode.jsonc` |
| 8 | CI and review | GitHub Actions, CODEOWNERS, pinned SDK and analysis level, NuGet audit |

## Start

Copy `step-0` **outside this repository**. An agent started inside the repository would also see
the other steps.

```bash
cp -r steps/step-0 ~/tripcurrency
cd ~/tripcurrency
git init -q && git add -A && git commit -qm "step-0" && git tag step-0
dotnet run doctor.cs
```

On the workshop VMs this is done already: your working folder is `~/workshop`, all steps are in `~/steps`.

## Catch up

Replace your working folder with any step, but keep its git history:

```bash
cd ~/workshop
rsync -a --delete --exclude .git --exclude bin --exclude obj ~/steps/step-3/ ./
git add -A && git commit -qm "catch up to step-3"
```

On Windows without `rsync`: delete everything except `.git`, then copy the step folder's content.

## Compare two steps

```bash
git diff --no-index steps/step-2 steps/step-3 -- ':!*/bin/*' ':!*/obj/*'
git diff --no-index steps/step-0/AGENTS.md steps/step-8/AGENTS.md
```

## Check a step

```bash
dotnet build TripCurrency.slnx && dotnet test --solution TripCurrency.slnx   # steps 0 to 4
dotnet run gate.cs -- --fast                                                 # from step 5
```
