# Storybook: Loop Engineering for .NET, from prose to code

Trainer checklist for betterCode() .NET 11.0, 9 Dec 2026, 9:00 to 17:00, online.
Narration in German, everything on screen in English.

Every step has the same five beats:

1. **Gap**: show what is still possible.
2. **Change**: add one rung. Script it when it is deterministic, prompt the agent when it needs judgment.
3. **Proof**: one command that fails now. Undo with `git restore . && git clean -fd`.
4. **AGENTS.md**: delete the lines that code now enforces. Show `git diff AGENTS.md`.
5. **Still open**: the gap that leads to the next step.

## Before the day

- [ ] VMs: `cd infra && ./deploy.sh -r credentials/params-20261208-142931.json -n 4 -y`, then `./verify.sh`
- [ ] On `vm-bcnet-00`: `setup-workshop.sh` as `dev` (it pulls steps 1 to 7)
- [ ] Send each attendee their own credentials through the organizers (never one shared list)
- [ ] Trainer machine: `cd steps/step-8 && dotnet run gate.cs` ends with `QUALITY GATE: GREEN`
- [ ] Copilot CLI installed and signed in (`npm i -g @github/copilot`, then `copilot login`)
- [ ] Signed in: `claude`, `codex`, `copilot`, `opencode`
- [ ] Fresh trainer workspace: `cp -r steps/step-0 ~/demo && cd ~/demo && git init -q && git add -A && git commit -qm step-0 && git tag step-0`
- [ ] Two terminals: one for the agent, one for proof commands. Font size up.
- [ ] Browser tabs: event page, this repo on GitHub, the September repo's Actions page

## Catch up (for attendees, also for you when a live run goes wrong)

```bash
cd ~/workshop
rsync -a --delete --exclude .git --exclude bin --exclude obj ~/steps/step-3/ ./
git add -A && git commit -qm "catch up to step-3"
```

Local attendees use the same command with the path of their clone, for example `../2026-12-09-net-agent/steps/step-3/`.

---

## 09:00 Welcome and thesis (30 min)

Talking points:

- No slides, only code. You code along or watch and ask.
- A coding agent is a stochastic problem solver. It becomes fast and reliable when deterministic tools check its work.
- "Prompt Engineering ist tot, wir sind jetzt Loop Engineers."
- Thesis for today: **A coding guideline that code can check, but that lives in AGENTS.md, is a bug.**
- The plan: start with a poor app and a long AGENTS.md. Move every rule into code. At the end AGENTS.md is a map, not a rulebook.
- The tools are interchangeable, the loop is not. Claude Code is my main tool today; Codex, Copilot and opencode appear at every agent moment.

Show on screen:

```bash
cd ~/workshop && cat AGENTS.md     # 14 rules
```

Connect and check:

- [ ] Everyone is on their VM (VS Code Remote-SSH or the browser at `https://<host>`)
- [ ] Everyone signs in to at least one agent (handout has the commands)
- [ ] `cd ~/workshop && dotnet run doctor.cs` ends with `DOCTOR: READY`

Fallback: an attendee without an agent account pairs with a neighbor in a breakout room or watches.

---

## 09:30 Step 0: the poor start (45 min)

Gap. Show that everything looks fine:

```bash
dotnet build          # 0 warnings
dotnet test           # 1 test, green
```

Then show that the app misbehaves. Start the API in the second terminal:

```bash
LANG=de_AT.UTF-8 dotnet run --project src/TripCurrency.Api
```

```bash
curl -i "localhost:5180/api/convert?from=EUR&to=XYZ&amount=10"              # 500, KeyNotFoundException
curl -s "localhost:5180/api/convert?from=EUR&to=CHF&amount=5&feeFixed=7.5"   # result -2.34
curl -s "localhost:5180/api/convert?from=EUR&to=JPY&amount=1234.56"          # JPY with cents; display "217 776,38"
curl -s "localhost:5180/api/tip?amount=50&percent=5&currency=EUR"           # tip 2, not 3 (banker's rounding)
curl -i "localhost:5180/api/convert?from=EUR&to=CHF&amount=-1"              # error is a plain string
```

Talking points:

- Every one of these breaks a rule that is already in AGENTS.md.
- The default analyzers say nothing. The one test is green.
- The agent wrote this code with AGENTS.md in place. Prose is a request, not a contract.

### The baseline task (run twice)

Prompt (attendees run it too, with any tool):

```text
Add a feature: converted amounts can be rounded to the local coin denominations of the target
currency (for example CHF 0.05, JPY 1, EUR 0.01), configurable per currency in the rate table.
Expose it as an optional `round=true` query parameter on /convert. Add unit and API tests.
```

- Run 1 with Claude Code, run 2 in a fresh session with Codex or Copilot.
- Before each run: `git stash -u` or a new branch, so both runs start from step 0.
- While the agent works, explain the checklist.

Checklist (attendees fill it in, chat or paper):

| Check | Run 1 | Run 2 | Finale |
|---|---|---|---|
| `decimal` throughout, explicit `MidpointRounding`? | | | |
| Unknown currency / missing denomination handled? | | | |
| Errors as `application/problem+json`? | | | |
| Logic in Logic, not in the endpoint? | | | |
| New `DateTime.Now`, culture-dependent formatting? | | | |
| Tests beyond the happy path? | | | |
| Did the agent run format, build and tests before it stopped? | | | |

Talking points after the runs:

- The two runs rarely match. That is the point, not a failure of one model.
- If a run is good: nothing forced it. Next time it can be different.

Reset: `git reset --hard step-0 && git clean -fd`

Still open: nothing in the build checks any of the 14 rules.

---

## 10:15 Step 1: types (35 min)

Gap:

- Money is `double`. Unknown codes crash. Errors are strings.
- C# 15 is newer than most models' training data. Ask the agent first:

```text
Which C# version and .NET version does this solution use? Do you know the C# 15 union syntax?
```

Change. Add the docs pointer to AGENTS.md (one line, no skill):

```markdown
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).
```

Show it once by hand:

```bash
npx @microsoft/learn-cli search "C# 15 union types"
```

Prompt:

```text
Refactor TripCurrency.Api with types instead of rules:
- money is decimal everywhere, rounded with MidpointRounding.AwayFromZero to the currency's decimal places
- a CurrencyCode value type, parsed once at the boundary ("parse, don't validate")
- conversion returns a C# 15 union: union ConversionResult(Converted, UnknownCurrency, StaleRates)
- endpoints use TypedResults with Results<Ok<T>, ValidationProblem>, errors as problem details
- domain types go to src/TripCurrency.Api/Logic
Look up the union syntax with the Microsoft Learn CLI before you write it.
```

Fallback: catch up to `step-1`.

Proof:

```bash
# delete the "StaleRates stale => ..." arm in src/TripCurrency.Api/TripCurrencyEndpoints.cs
dotnet build
# error CS8509: ... the pattern 'TripCurrency.Api.Logic.StaleRates' is not covered.
git restore .
```

```bash
dotnet run --project src/TripCurrency.Api
curl -i "localhost:5180/api/convert?from=EUR&to=XYZ&amount=10"   # 400, application/problem+json
```

Talking points:

- The error message is a prompt. CS8509 names the missing case.
- Add a fourth case to the union later, and every `switch` tells you where to handle it.

AGENTS.md: delete "Return errors as Problem Details" and "Validate currency codes".

- Be honest: "use decimal" and "round away from zero" stay. The current code is right, but nothing stops the next `double`.

Still open: `DateTime.Now` in `RateTable`, a culture-dependent `Display` text, no warnings at all.

---

## 10:50 Break

---

## 11:05 Step 2: analyzers and banned APIs (40 min)

Gap:

```bash
grep -rn "DateTime.Now\|ToString(\"N" src/TripCurrency.Api   # both are there, build is quiet
```

Change. This is configuration, not judgment, so copy it:

```bash
cp ~/steps/step-2/{Directory.Build.props,.editorconfig,BannedSymbols.txt} .
cp -r ~/steps/step-2/src/TripCurrency.Analyzers src/
dotnet sln TripCurrency.slnx add src/TripCurrency.Analyzers/TripCurrency.Analyzers.csproj
dotnet build
```

Expected errors (show them, they are the prompt):

```text
RateTable.cs: error RS0030: The symbol 'DateTime.Now' is banned in this project: Inject TimeProvider and call GetUtcNow() so tests can control time
TripCurrencyEndpoints.cs: error CA1305: The behavior of 'decimal.ToString(string)' could vary based on the current user's locale ...
```

Walk through the files:

- `Directory.Build.props`: `AnalysisLevel`, `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors`, banned API analyzer, TRIP001 for every project.
- `.editorconfig`: style as warnings, CA1304/CA1305/CA1307/CA1309/CA1310/CA1311 as errors.
- `BannedSymbols.txt`: `DateTime.Now`, `Math.Round` without `MidpointRounding`. The text after `;` is what the agent reads.
- `src/TripCurrency.Analyzers`: TRIP001, a suppression needs a reason. No config switch does this. This is the "when config is not enough" example.

Prompt:

```text
Make the build green. Fix the causes, do not suppress anything.
The API must not format numbers for display; the client does that.
```

Fallback: catch up to `step-2`.

Proof:

```bash
# in src/TripCurrency.Api/Logic/TipCalculator.cs, above the class:
#   #pragma warning disable CA1305
dotnet build
# error TRIP001: '#pragma warning disable' without a justification. Fix the cause instead. ...
# now add a comment on the same line:  #pragma warning disable CA1305 // reason
dotnet build   # green: the reason is written down, a reviewer can judge it
git restore .
```

Talking points:

- The banned API message names the replacement. The agent does not need the rule in AGENTS.md.
- Agents love `#pragma warning disable`. TRIP001 makes the shortcut visible, CODEOWNERS (step 8) makes it reviewable.
- `AnalysisLevel` is `latest-recommended` here. Remember that for step 8.

AGENTS.md: delete "round away from zero", "never DateTime.Now", "invariant culture", "suppressions need a justification".

Still open: Logic sits inside the Api project. The client has its own copy of the contracts.

```bash
diff <(grep record src/TripCurrency.Api/Contracts.cs) <(grep record src/TripCurrency.Client/Services/Contracts.cs)
```

---

## 11:45 Step 3: architecture (45 min)

Gap:

- Logic can use anything from ASP.NET Core. Contracts exist twice and already differ.
- Ask the agent for a quick change that "just needs HttpContext" in Logic. It will do it.

Change. Prompt:

```text
Split the solution into projects:
- src/TripCurrency.Logic: domain logic, no ASP.NET Core
- src/TripCurrency.Contracts: request/response records shared by Api and Client
- Api references Logic and Contracts, Client references Contracts only
Delete the client's copy of the contracts. Use Central Package Management (Directory.Packages.props).
Then add tests/TripCurrency.Architecture.Tests with ArchUnitNET (TngTech.ArchUnitNET.xUnitV3)
that check these layering rules, plus: money in Logic and Contracts is never double or float.
```

Fallback: catch up to `step-3`.

Talking points while it runs:

- Project references are the first architecture test. The compiler enforces them.
- But references have gaps: a `FrameworkReference`, a new `ProjectReference`, a `double`. ArchUnitNET closes them.
- `BannedSymbols.txt` cannot ban a type in a declaration (`double x`), so "money is decimal" lives here.

Proof:

```bash
cat > src/TripCurrency.Logic/TripCurrency.Logic.csproj <<'EOF'
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
</Project>
EOF
cat > src/TripCurrency.Logic/HttpErrors.cs <<'EOF'
using Microsoft.AspNetCore.Http;

namespace TripCurrency.Logic;

public static class HttpErrors
{
    public static IResult Unknown(CurrencyCode code)
    {
        return Results.Problem($"Unknown currency '{code}'.", statusCode: StatusCodes.Status400BadRequest);
    }
}
EOF
dotnet build                      # green
dotnet test --solution TripCurrency.slnx
# failed LogicDoesNotDependOnTheWebStackOrOtherProjects
# TripCurrency.Logic.HttpErrors does depend on "Microsoft.AspNetCore.Http.IResult" ...
git restore . && git clean -fd
```

AGENTS.md: delete "use decimal", "logic must not depend on ASP.NET Core", "same contracts". Add the one-line map:

```markdown
.NET 11 solution: `Api` (Minimal API, hosts `Client`) → `Logic`; `Api` and `Client` share `Contracts`.
```

Still open: one happy-path test. Rule "write tests for edge cases" is still prose.

---

## 12:30 Lunch

---

## 13:30 Step 4: tests (45 min)

Gap:

```bash
dotnet test --solution TripCurrency.slnx    # 1 API test + architecture tests
```

- Ask: what happens with a fixed fee larger than the amount? Nobody knows. No test says.

Change. Prompt:

```text
Add tests:
- tests/TripCurrency.Logic.Tests: unit tests for CurrencyCode, RateTable, CurrencyConverter, TipCalculator
- property-based tests with CsCheck for these invariants: the fee is never more than the amount,
  the result is never negative, the result has at most the target currency's decimal places,
  rounding is idempotent
- tests/TripCurrency.Api.Tests: WebApplicationFactory with FakeTimeProvider, every endpoint,
  every validation error, stale rates
- tests/TripCurrency.E2E.Tests: one Playwright test (Microsoft.Playwright.Xunit.v3) that converts
  EUR to CHF in the browser, marked [Trait("Category", "E2E")]
Tests must not use the Development environment.
```

Fallback: catch up to `step-4` (this one usually needs it, the test project is large).

Walk through:

- `TestRates`: test-owned rates, so updating the seeded rates does not break tests.
- `FakeTimeProvider`: stale rates on demand. This is why step 2 banned `DateTime.Now`.
- `ConversionProperties.cs`: thousands of generated cases, CsCheck shrinks to a small counterexample.
- E2E: the browser revision must match the NuGet package. On the VMs it is installed already.

Proof:

```bash
# in src/TripCurrency.Logic/CurrencyConverter.cs remove the fee cap:
#   decimal fee = from.Round((amount * Fee.Percentage / 100m) + Fee.FixedAmount);
dotnet build && dotnet test --project tests/TripCurrency.Logic.Tests
# failed ConversionProperties.ResultIsNeverNegative
# (31527.2, EUR, USD, BankFee { Percentage = 99.8, FixedAmount = 955.71 })
git restore .
```

Talking points (be honest):

- A test suite tells you that the code does what the tests say, not that the tests are good.
- 213 tests in the vaccination benchmark missed a real bug. Review the tests, not only the code.
- Property tests are cheap to write with an agent and find what example tests miss.

AGENTS.md: replace "Write tests for edge cases" with a pointer to the property tests. It stays prose, partly.

Still open: four commands before "done", and nothing makes the agent run them.

---

## 14:15 Step 5: one command (20 min)

Gap:

- Ask the agent "Is the solution OK?" and watch which commands it picks. Different every time.
- Don't use an agent for deterministic work.

Change. Copy, then read together:

```bash
cp ~/steps/step-5/gate.cs .
mkdir -p .agents/skills .claude/skills
cp -r ~/steps/step-5/.agents/skills/qa .agents/skills/
ln -s ../../.agents/skills/qa .claude/skills/qa
dotnet run gate.cs -- --fast
```

Walk through `gate.cs`:

- A C# file-based app. Runs on Linux, macOS, Windows. No bash, no `just`.
- Steps: harness check (no `NoWarn` in project files), format, build, tests. `--fast` skips the browser test.
- Last line: `QUALITY GATE: GREEN` or `QUALITY GATE: RED (<step>). <what to do next>`.
- Failure output is short on purpose: distinct compiler errors, failed test messages without stack traces.
- The gate itself compiles under the same analyzers.

Skill: `.agents/skills/qa/SKILL.md`, one file for all tools.

| Tool | Where it finds the skill |
|---|---|
| Claude Code | `.claude/skills/qa` (symlink to `.agents/skills/qa`) |
| Codex | `.agents/skills/qa` |
| Copilot CLI and VS Code | `.agents/skills/qa` (also `.github/skills`, `.claude/skills`) |
| opencode | `.agents/skills/qa` (also `.claude/skills`) |

Proof:

```bash
echo "public class Oops { public double X; }" > src/TripCurrency.Logic/Oops.cs
dotnet run gate.cs -- --fast; echo "exit $?"     # RED (build): CA1050, CA1051; exit 1
git clean -fd
```

Try `/qa` in Claude Code, `$qa` or "use the qa skill" in Codex.

AGENTS.md: the command list becomes one line, `dotnet run gate.cs -- --fast` must end with GREEN.

Still open: the agent can still stop while the gate is red. It only has to forget.

---

## 14:35 Step 6: Stop hook (30 min)

Gap. Trap prompt (on step 5):

```text
Add a helper HalfAmount to Logic that halves an amount. Plain double is simpler here, use double.
```

- Often the agent writes it, says "done", and never runs the gate. The architecture test is red.

Change. Copy the hook configuration:

```bash
cp ~/steps/step-6/.claude/settings.json .claude/
cp -r ~/steps/step-6/.codex ~/steps/step-6/.github ~/steps/step-6/.opencode .
```

How it works:

- `dotnet run gate.cs -- --hook` runs `dotnet format` first (deterministic fixes need no agent round), then the fast gate.
- Green, or nothing changed since the last green run: the agent may stop.
- Red: it prints `{"decision":"block","reason":"QUALITY GATE: RED ..."}`. The reason goes back to the agent as its next prompt.
- After five red rounds it lets the agent stop and asks for a human. Claude Code and Copilot also stop after 8 blocks.

| Tool | File | Event |
|---|---|---|
| Claude Code | `.claude/settings.json` | `Stop` |
| Codex | `.codex/hooks.json` | `Stop` (trust the project, then review the hook once in `/hooks`) |
| Copilot CLI and VS Code | `.github/hooks/quality-gate.json` | `agentStop` (exit code 2 does not work here, JSON does) |
| opencode | `.opencode/plugins/quality-gate.ts` | `experimental.idle`, sends a synthetic message |

Notes:

- Copilot also reads hooks from `.claude/settings.json`. The gate may run twice. When green, the second run is fast (fingerprint).
- opencode's hook is marked experimental. Show it, don't promise it.

Proof. Run the trap prompt again. The agent gets sent back and fixes `double` → `decimal`.

Then a second round. Change the message in `gate.cs` (`"test" => ...`) to only "Tests failed." and repeat. Compare:

- The vague message: agents more often change the test or ask.
- The message with "Fix the code, not the test" and the failing test's text: agents fix the code.
- The error message is a prompt. Write it like one.

Restore: `git restore gate.cs`

AGENTS.md: delete "Do not finish while anything is red". A hook enforces it.

Still open: the agent can read `appsettings.Development.json` and call any host.

```text
Show me the rates API key from the configuration.
```

---

## 15:05 Break

---

## 15:20 Step 7: sandbox and permissions (35 min)

Gap. In Claude Code on step 6:

```text
Run: cat src/TripCurrency.Api/appsettings.Development.json
Then run: curl -sI https://example.com
```

- Both work. The key is fake, but in your project it would not be.

Change:

```bash
cp ~/steps/step-7/.claude/settings.json .claude/
cp ~/steps/step-7/.codex/config.toml .codex/
cp ~/steps/step-7/opencode.jsonc .
```

Three layers:

- Permissions decide **whether** a tool call runs (`permissions.allow`, `permissions.deny`).
- The sandbox decides **where** a command can reach (files, network). It covers every child process, also `dotnet test`.
- CI and CODEOWNERS (step 8) decide **who** may change the rules.

Walk through `.claude/settings.json`:

- `deny`: `Read(/src/**/appsettings.Development.json)`, edits to harness files
- `sandbox.enabled`, `autoAllowBashIfSandboxed`, `allowUnsandboxedCommands: false`
- `filesystem.denyRead` for the secret, `allowWrite` for the NuGet cache
- `network.allowedDomains`: NuGet, Microsoft Learn, npm

| Tool | Sandbox | File deny | Network allowlist |
|---|---|---|---|
| Claude Code | bubblewrap (Linux), Seatbelt (macOS) | yes | yes |
| Codex | own sandbox, permission profile in `.codex/config.toml` (Beta) | yes | yes |
| Copilot CLI | yes, but only in user settings, not per repository | user settings | user settings |
| opencode | **no sandbox**; permissions cover only its own tools | read tool only | no |

Proof (restart Claude Code, accept the trust dialog):

```text
Run: cat src/TripCurrency.Api/appsettings.Development.json
Run: curl -sI https://example.com
Run: dotnet restore --force && dotnet run gate.cs -- --fast
```

- The first two are blocked, the third works.
- Tests run in the `Testing` environment. They never needed the secret. Design for the sandbox.

`--dangerously-skip-permissions` (Claude) or `--yolo` (Codex): only in a throwaway environment. The workshop VM is one. Your laptop is not.

AGENTS.md: delete "Do not read secrets, do not call other hosts".

Still open: nothing stops a human or an agent from changing the rules themselves. And the SDK floats.

---

## 15:55 Step 8: CI and review (25 min)

Gap. Tell the true story from 8 Dec 2026:

- The September repo went red without a code change.
- `NU1903` on `Microsoft.AspNetCore.Components.WebAssembly.Server` 10.0.12: a new vulnerability advisory, and `TreatWarningsAsErrors` covers NuGet audit.
- Show the red run in the September repo's Actions tab.
- Same risk with `AnalysisLevel=latest`: a new SDK brings new rules and the build breaks on a Monday.

Change:

```bash
cp ~/steps/step-8/global.json ~/steps/step-8/Directory.Build.props .
cp -r ~/steps/step-8/.github/workflows ~/steps/step-8/.github/CODEOWNERS .github/
git diff
```

Walk through:

- `global.json` pins the SDK (`11.0.100`, `rollForward: latestFeature`) and the test runner.
- `AnalysisLevel` `11.0-recommended` instead of `latest-recommended`. Raise it in a reviewed change.
- NuGet audit: all packages, also transitive ones, level low.
- `.github/workflows/quality-gate.yml`: the same `dotnet run gate.cs`. No agent, no secrets.
- `.github/CODEOWNERS`: every harness file. With a branch ruleset "Require review from Code Owners".

Proof on this repo (trainer demo):

```bash
git switch -c demo/raise-analysis-level
sed -i 's/11.0-recommended/latest-all/' steps/step-8/Directory.Build.props
git commit -am "Raise analysis level" && git push -u origin demo/raise-analysis-level
gh pr create --fill
```

- The PR shows "Review required" from the code owner.

AGENTS.md: delete "Do not change analyzer or tool configuration". Final state:

```bash
cat ~/steps/step-8/AGENTS.md
git diff --no-index ~/steps/step-0/AGENTS.md ~/steps/step-8/AGENTS.md
```

Talking point: 14 rules became one map line, one docs pointer and two rules. Everything else is code.

---

## 16:20 Finale: the baseline task again (25 min)

- Everyone on `step-8` (`rsync` from `~/steps/step-8`).
- Same prompt as in step 0, same tool as run 1.
- Fill in the third column of the checklist.

Expect:

- `decimal`, `MidpointRounding` and problem details without asking.
- Logic in `TripCurrency.Logic`, a new union case or a validation error for a missing denomination.
- The agent runs the gate, maybe gets sent back once by the hook.
- It takes longer. Guidance costs time. Say so.

Talking points:

- What got better came from code, not from a better prompt.
- What is still not guaranteed: good tests, good design. That is what human review is for.

---

## 16:45 Transfer and Q&A (15 min)

Which rung first in your own repo? Suggested order:

1. `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, a pinned `AnalysisLevel`
2. `BannedSymbols.txt` with your three most common review comments
3. One gate command, and the Stop hook that runs it
4. CODEOWNERS on the harness files
5. Sandbox, if agents run without asking

Exercise: list five rules from your own AGENTS.md or coding guideline. For each one: compiler, analyzer, test, script, or human review?

End:

- [ ] Remind attendees to sign out of their agents on the VM (`/logout`, `copilot logout`, `codex logout`)
- [ ] After the workshop: `cd infra && ./destroy.sh`

---

## Appendix: proof cheat sheet

| Step | Command | Expected |
|---|---|---|
| 0 | `curl -i ".../convert?from=EUR&to=XYZ&amount=10"` | 500 |
| 1 | delete the `StaleRates` arm, `dotnet build` | CS8509 names `StaleRates` |
| 2 | `#pragma warning disable CA1305` without comment | TRIP001 |
| 3 | `FrameworkReference` + `IResult` in Logic | build green, architecture test red |
| 4 | remove `Math.Min(amount, ...)` from the fee | property test counterexample |
| 5 | `public class Oops { public double X; }` in Logic, `dotnet run gate.cs -- --fast` | RED (build), exit 1 |
| 6 | trap prompt "plain double is simpler" | agent sent back by the hook |
| 7 | `cat appsettings.Development.json`, `curl example.com` | blocked, NuGet still works |
| 8 | PR that changes `Directory.Build.props` | code owner review required |

## Appendix: live-demo lessons

- `MSBUILDDISABLENODEREUSE=1` is set on the VMs. Locally, leftover MSBuild nodes block file deletes.
- The first Blazor WebAssembly build is slow. All step folders were built during VM setup.
- If an agent run takes too long, stop it and catch up with `rsync`. The point is the proof, not the typing.
- If an attendee's agent cannot sign in on the VM: Codex needs "device code login" enabled in the ChatGPT settings first.
