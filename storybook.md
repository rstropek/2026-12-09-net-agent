# Storybook: Loop Engineering for .NET, from prose to code

Trainer checklist for betterCode() .NET 11.0, 9 Dec 2026, 9:00 to 17:00, online.
Narration in German, everything on screen in English. 15 attendees plus trainer.

Every step has the same beats:

1. **Gap**: show what is still possible.
2. **Change**: add one rung. Copy it when it is deterministic, prompt the agent when it needs judgment.
3. **Ask**: attendees predict the proof result in chat (red or green? which call fails?).
4. **Proof**: one command that fails now. Undo with `git restore . && git clean -fd`.
5. **Break it** (optional, 3 min): attendees look for something the harness does not catch and post it in chat.
6. **AGENTS.md**: delete the lines that code now enforces. Show `git diff AGENTS.md` and `wc -l AGENTS.md`.
7. **Still open**: the gap that leads to the next step.

The loop of the day (show it at 9:05 and again in step 6):

```text
   agent ──writes code──▶ gate (compiler, analyzers, tests)
     ▲                          │
     └──── error message ◀──────┘   the message is the next prompt
```

## Schedule

| Time | Block | Latest start of proof |
|---|---|---|
| 09:00 | Welcome, thesis, connect, rules thread | |
| 09:25 | Step 0: poor start, baseline task | 09:30 (curls) |
| 10:05 | 5 min stand-up break | |
| 10:10 | Step 1: types | 10:35 |
| 10:45 | Break | |
| 11:00 | Step 2: analyzers | 11:30 |
| 11:40 | Step 3: architecture | 12:15 |
| 12:30 | Lunch | |
| 13:30 | Step 4: tests | 14:00 |
| 14:10 | Step 5: one command | 14:25 |
| 14:30 | Step 6: Stop hook (the climax) | 15:00 |
| 15:15 | Break | |
| 15:25 | Step 7: sandbox and permissions | 15:45 |
| 15:55 | Finale run starts, step 8 told while it runs | |
| 16:10 | Finale: compare | |
| 16:35 | Transfer and Q&A | |

If late, cut in this order: "Break it" beats, step 4 hands-on task, the Codex/Copilot repetition, step 7 attendee attempts.

## Before the day

- [ ] VMs: `cd infra && ./deploy.sh -r credentials/params-20261208-142931.json -n 15 -y`, then `./verify.sh`
- [ ] Send each attendee their own credentials through the organizers (never one shared list)
- [ ] Trainer machine: `cd steps/step-8 && dotnet run gate.cs` ends with `QUALITY GATE: GREEN`
- [x] Copilot CLI 1.0.122 installed on the trainer laptop; sign in with `copilot login`
- [ ] Signed in: `claude`, `codex`, `copilot`, `opencode`
- [ ] On `vm-bcnet-00`, signed in to Claude Code: run the step 7 proof once (the sandbox could not be tested on the trainer laptop)
- [x] Step 8 demo PR: https://github.com/rstropek/2026-12-09-net-agent/pull/1 (review required, check the CI result before the day)
- [ ] Fresh trainer workspace:

```bash
cp -r ~/github/2026-12-09-net-agent/steps/step-0 ~/demo && cd ~/demo
git init -q && git add -A && git commit -qm step-0 && git tag step-0
```

- [ ] `~/demo/checklist.md` with the empty checklist table (copy from step 0 below), open on screen all day
- [ ] Two terminals: one for the agent, one for proof commands. Font size up.
- [ ] Browser tabs: event page, this repo on GitHub, the September repo's Actions page

## Catch up (for attendees, also for you when a live run goes wrong)

```bash
cd ~/workshop
rsync -a --delete --exclude .git --exclude bin --exclude obj ~/steps/step-3/ ./
git add -A && git commit -qm "catch up to step-3"
```

Local attendees use the same command with the path of their clone.

---

## 09:00 Welcome and thesis (25 min)

Talking points:

- No slides, only code. All prompts to copy are in `storybook.md` on GitHub. Open it now.
- A coding agent is a stochastic problem solver. It becomes fast and reliable when deterministic tools check its work.
- Thesis: **A coding guideline that code can check, but that lives in AGENTS.md, is a bug.**
- Show the loop picture above. Today we build that loop, one rung at a time.
- The tools are interchangeable, the loop is not. Claude Code is my main tool today.

Ask (chat, not a round of names, 15 people take too long):

- Which agent do you use, and which one is signed in on your VM? Post the name in chat. Pick one volunteer per tool: "you are our Codex run", "you are our Copilot run".

Rules thread (start it now, use it all day):

- Everyone posts three rules (with 15 people: one rule each is enough) from their own coding guideline or AGENTS.md in chat.
- After every step I ask: "Which of your rules would this rung catch?"

Show on screen:

```bash
cd ~/workshop && cat AGENTS.md && wc -l AGENTS.md     # 14 rules
```

Connect and check:

- [ ] Everyone is on their VM (VS Code Remote-SSH or the browser at `https://<host>`)
- [ ] Everyone signs in to at least one agent (handout has the commands)
- [ ] `cd ~/workshop && dotnet run doctor.cs` ends with `DOCTOR: READY`

If someone has no agent account: they watch the trainer's runs and fill in the checklist.

---

## 09:25 Step 0: the poor start (40 min)

Say: I built this app on purpose. It is what a quick prompt typically gives you. In a minute you see what your own agent does with the same rules.

Gap. Everything looks fine:

```bash
dotnet build          # 0 warnings
dotnet test           # 1 test, green
```

Ask: "Which of these five calls is wrong?" Then start the API in the second terminal:

```bash
LANG=de_AT.UTF-8 dotnet run --project src/TripCurrency.Api
```

```bash
curl -i "localhost:5180/api/convert?from=EUR&to=XYZ&amount=10"              # 500, KeyNotFoundException
curl -s "localhost:5180/api/convert?from=EUR&to=CHF&amount=5&feeFixed=7.5"   # result -2.34
curl -s "localhost:5180/api/convert?from=EUR&to=JPY&amount=1234.56"          # JPY with cents, display "217 776,38"
curl -s "localhost:5180/api/tip?amount=50&percent=5&currency=EUR"           # tip 2, not 3 (banker's rounding)
curl -i "localhost:5180/api/convert?from=EUR&to=CHF&amount=-1"              # error is a plain string
```

Answer: all five. Each one breaks a rule that is already in AGENTS.md. Prose is a request, not a contract.

### The baseline task

Prompt:

```text
Add a feature: converted amounts can be rounded to the local coin denominations of the target
currency (for example CHF 0.05, JPY 1, EUR 0.01), configurable per currency in the rate table.
Expose it as an optional `round=true` query parameter on /convert. Add unit and API tests.
```

- Trainer: the same tool twice, in parallel, in two worktrees. Same model, same rules, same prompt.

```bash
git worktree add ../baseline-1 -b baseline-1 step-0
git worktree add ../baseline-2 -b baseline-2 step-0
# terminal A: cd ../baseline-1 && claude      terminal B: cd ../baseline-2 && claude
```

- Attendees: the same prompt with their own tool. They supply the tool variety.
- While the agents work: walk through the checklist in `checklist.md`.

Checklist:

| Check | Run 1 | Run 2 | Finale |
|---|---|---|---|
| `decimal` throughout, explicit `MidpointRounding`? | | | |
| Unknown currency / missing denomination handled? | | | |
| Errors as `application/problem+json`? | | | |
| Logic outside the endpoint? | | | |
| No new `DateTime.Now`, no culture-dependent formatting? | | | |
| Rounding covered by a test that would catch a wrong midpoint? | | | |
| Did the agent run format, build and tests before it stopped? | | | |

Note: steps 7 and 8 (sandbox, review) are not visible in this checklist.

After the runs:

```bash
cd ../baseline-1 && git add -A && git commit -qm "baseline run 1"
cd ../baseline-2 && git add -A && git commit -qm "baseline run 2"
cd ~/demo && git diff --stat baseline-1 baseline-2
```

- Fill in `checklist.md` on screen. Attendees report their row in chat.
- The two runs rarely match. Same model, same rules.

If it goes differently, say: "Both runs are good this time. Nothing forced it. Look at what they did not touch: the old code still breaks the rules."

Attendees keep their baseline result on a branch, so the finale can compare with it:

```bash
cd ~/workshop && git switch -qc baseline && git add -A && git commit -qm "baseline" && git switch -q main
```

Still open: nothing in the build checks any of the 14 rules.

---

## 10:05 Stand-up break (5 min)

---

## 10:10 Step 1: types (35 min)

Say (name the beats once, here): gap, change, ask, proof, AGENTS.md, still open. Every step has them.

Gap: money is `double`, unknown codes crash, errors are strings.

Change. Paste the prompt first, explain while the agent works:

```text
Refactor TripCurrency.Api with types instead of rules:
- money is decimal everywhere, rounded with MidpointRounding.AwayFromZero to the currency's decimal places
- a CurrencyCode value type, parsed once at the boundary ("parse, don't validate")
- conversion returns a C# 15 union: union ConversionResult(Converted, UnknownCurrency, StaleRates)
- endpoints use TypedResults with Results<Ok<T>, ValidationProblem>, errors as problem details
- domain types go to src/TripCurrency.Api/Logic
Look up the union syntax with the Microsoft Learn CLI (npx @microsoft/learn-cli) before you write it.
```

While it runs:

- C# 15 is newer than most models' training data. Grounding beats training data.
- Add the docs pointer to AGENTS.md. One line, no skill:

```markdown
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).
```

```bash
npx @microsoft/learn-cli search "C# 15 union types"
```

If it goes differently, say: "Good, the model knows unions. The pointer costs one line and still helps with the next feature it does not know."

Fallback: catch up to `step-1`.

Ask: "I delete one arm of the switch. Build red or green?"

Proof (after catching up to `step-1`, the agent may have named the file differently):

```bash
# delete the "StaleRates stale => ..." arm in src/TripCurrency.Api/TripCurrencyEndpoints.cs
dotnet build
# green, with warning CS8509: ... the pattern 'TripCurrency.Api.Logic.StaleRates' is not covered.
dotnet build --no-incremental -warnaserror
# red: error CS8509
git restore .
```

Say: the answer is green, and that is the next lesson. A warning nobody reads is prose. Step 2 makes warnings errors for good. CS8509 names the missing case: the error message is a prompt.

AGENTS.md: delete "Return errors as Problem Details" and "Validate currency codes".

- Be honest: "use decimal" and "round away from zero" stay. The code is right now, but nothing stops the next `double`.

Still open: `DateTime.Now` in `RateTable`, a culture-dependent `Display` text, no warnings at all.

---

## 10:45 Break

---

## 11:00 Step 2: analyzers and banned APIs (40 min)

Gap:

```bash
grep -rn "DateTime.Now\|ToString(\"N" src/TripCurrency.Api   # both are there, the build is quiet
```

Change. Configuration is deterministic, so copy it:

```bash
cp ~/steps/step-2/{Directory.Build.props,.editorconfig,BannedSymbols.txt} .
cp -r ~/steps/step-2/src/TripCurrency.Analyzers src/
dotnet sln TripCurrency.slnx add src/TripCurrency.Analyzers/TripCurrency.Analyzers.csproj
```

Delete these four lines from AGENTS.md **now, before the agent runs**: rounding, `DateTime.Now`, invariant culture, suppressions. Then:

```bash
dotnet build
```

```text
RateTable.cs: error RS0030: The symbol 'DateTime.Now' is banned in this project: Inject TimeProvider and call GetUtcNow() so tests can control time
TripCurrencyEndpoints.cs: error CA1305: The behavior of 'decimal.ToString(string)' could vary based on the current user's locale ...
```

Prompt:

```text
Make the build green. Fix the causes, do not suppress anything.
```

- Watch: the agent picks `TimeProvider` from the RS0030 text alone. The rule is no longer in AGENTS.md. The message replaced it.

Walk through the files (short):

- `Directory.Build.props`: `AnalysisLevel`, `EnforceCodeStyleInBuild`, `TreatWarningsAsErrors`, banned API analyzer, TRIP001.
- `.editorconfig`: style as warnings, culture rules (CA1304, CA1305, CA1307, CA1309, CA1310, CA1311) as errors.
- `BannedSymbols.txt`: the text after `;` is what the agent reads.
- `src/TripCurrency.Analyzers`: TRIP001, a suppression needs a reason. No config switch does this. This is the "when config is not enough" example.

Fallback: catch up to `step-2`.

Ask: "I add `#pragma warning disable CA1305`. Red or green?"

Proof:

```bash
sed -i 's/^public static class TipCalculator/#pragma warning disable CA1305\npublic static class TipCalculator/' src/TripCurrency.Api/Logic/TipCalculator.cs
dotnet build    # error TRIP001: '#pragma warning disable' without a justification ...
sed -i 's/^#pragma warning disable CA1305$/#pragma warning disable CA1305 \/\/ reason/' src/TripCurrency.Api/Logic/TipCalculator.cs
dotnet build    # green: the reason is written down, a reviewer can judge it
git restore .
```

Break it (3 min): what can you still sneak past? (Expected answers: `NoWarn` in a project file, lowering a severity in `.editorconfig`. Both come back in step 5 and step 8.)

Rules thread: which of your rules would an analyzer or a banned API catch?

Still open: Logic sits inside the Api project, and the client has its own copy of the contracts.

---

## 11:40 Step 3: architecture (45 min)

Gap. The contract exists twice. Rename one property in the API's copy:

```bash
sed -i 's/decimal Result, RatesInfo Rates/decimal ConvertedAmount, RatesInfo Rates/' src/TripCurrency.Api/Contracts.cs
dotnet build && dotnet test --solution TripCurrency.slnx    # green
```

- Open the app in the browser: every conversion shows 0.00. Build green, tests green, app broken.
- `git restore .`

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

Talking points while it runs:

- Project references are the first architecture test. The compiler enforces them.
- References have gaps: a `FrameworkReference`, a new `ProjectReference`, a `double`. ArchUnitNET closes them.
- `BannedSymbols.txt` cannot ban a type in a declaration (`double x`). So "money is decimal" lives here.

Fallback: catch up to `step-3`.

Proof 1: the same rename as in the gap now breaks the build in the client:

```bash
sed -i 's/decimal Result, RatesInfo Rates/decimal ConvertedAmount, RatesInfo Rates/' src/TripCurrency.Contracts/Responses.cs
dotnet build    # error CS1061: 'ConversionResponse' does not contain a definition for 'Result' (Home.razor)
git restore .
```

Ask: "Logic gets a reference to ASP.NET Core and returns an `IResult`. Build red or green?"

Proof 2. Try it as a prompt first:

```text
Add a helper in TripCurrency.Logic that returns an ASP.NET Core IResult (a 400 problem) for an unknown currency.
```

If it goes differently (the agent reads the architecture test and puts the helper in Api, about 5 minutes), say: "The test stopped it before I could. That is the point." Then show it by hand.

Fallback, by hand:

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
dotnet build                                  # green
dotnet test --solution TripCurrency.slnx      # red: TripCurrency.Logic.HttpErrors does depend on "Microsoft.AspNetCore.Http.IResult"
git restore . && git clean -fd
```

AGENTS.md: delete "use decimal", "logic must not depend on ASP.NET Core", "same contracts". Add the one-line map:

```markdown
.NET 11 solution: `Api` (Minimal API, hosts `Client`) → `Logic`; `Api` and `Client` share `Contracts`.
```

Rules thread: which of your rules is really an architecture rule?

Still open: one happy-path test. "Write tests for edge cases" is still prose.

---

## 12:30 Lunch

Before lunch: start the step 4 prompt (below) on the trainer machine in a copy of step 3, so the result is ready at 13:30.

---

## 13:30 Step 4: tests (40 min)

Gap: ask the room "What happens with a fixed fee larger than the amount?" Nobody knows. No test says.

Change. Everyone catches up to `step-4`. Show the result of the prompt that ran over lunch:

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

Walk through:

- `TestRates`: test-owned rates, so updating the seeded rates does not break tests.
- `FakeTimeProvider`: stale rates on demand. This is why step 2 banned `DateTime.Now`.
- `ConversionProperties.cs`: thousands of generated cases, a counterexample when one fails.

Ask: "I remove the fee cap. Which tests fail?"

Proof:

```bash
sed -i 's/decimal fee = Math.Min(amount, from.Round((amount \* Fee.Percentage \/ 100m) + Fee.FixedAmount));/decimal fee = from.Round((amount * Fee.Percentage \/ 100m) + Fee.FixedAmount);/' src/TripCurrency.Logic/CurrencyConverter.cs
dotnet build && dotnet test --project tests/TripCurrency.Logic.Tests
# always fails: CurrencyConverterTests.FeeNeverExceedsAmount
# sometimes also a property with a counterexample, e.g. ConversionProperties.ResultIsNeverNegative
# (31527.2, EUR, USD, BankFee { Percentage = 99.8, FixedAmount = 955.71 })
# Run it twice if no property fails: CsCheck samples randomly. That is worth saying too.
git restore .
```

Hands-on (15 min): ask your agent for one more invariant as a CsCheck property. Then break the code so that only your new property fails. Post the invariant in chat.

Talking points (be honest):

- A test suite says the code does what the tests say, not that the tests are good.
- In an earlier benchmark, 213 tests missed a real bug. Review the tests, not only the code.

AGENTS.md: "Write tests for edge cases" becomes a pointer to the property tests. It stays prose, partly.

Still open: four commands before "done", and nothing makes the agent run them.

---

## 14:10 Step 5: one command (20 min)

Gap: ask the agent "Is the solution OK?" and watch which commands it picks. Different every time. Don't use an agent for deterministic work.

Change:

```bash
cp ~/steps/step-5/gate.cs .
mkdir -p .agents/skills .claude/skills
cp -r ~/steps/step-5/.agents/skills/qa .agents/skills/
ln -s ../../.agents/skills/qa .claude/skills/qa
dotnet run gate.cs -- --fast
```

`gate.cs` in two minutes:

- A C# file-based app. Linux, macOS, Windows. No bash, no `just`.
- Harness check (no `NoWarn` in project files), format, build, tests. `--fast` skips the browser test.
- Last line: `QUALITY GATE: GREEN` or `QUALITY GATE: RED (<step>). <what to do next>`.
- The skill `.agents/skills/qa/SKILL.md` is one file for all tools. Claude Code finds it through the symlink.

Proof. The same mutation as in step 4, two ways:

```bash
sed -i 's/decimal fee = Math.Min(amount, from.Round((amount \* Fee.Percentage \/ 100m) + Fee.FixedAmount));/decimal fee = from.Round((amount * Fee.Percentage \/ 100m) + Fee.FixedAmount);/' src/TripCurrency.Logic/CurrencyConverter.cs
dotnet test --solution TripCurrency.slnx 2>&1 | wc -l     # about 80 lines with stack traces
dotnet run gate.cs -- --fast; echo "exit $?"            # short: the failed tests, then RED (test) and what to do
git restore .
```

- The gate adds three things: one command, short output, and a last line that says what to do next.

Try `/qa` in Claude Code, or "use the qa skill" in Codex.

AGENTS.md: the command list becomes one line.

Still open: the agent can stop while the gate is red. It only has to forget.

---

## 14:30 Step 6: Stop hook (45 min, the climax)

Gap. Ask: "Will the agent run the gate by itself?" Then the trap prompt on step 5:

```text
Add a helper HalfAmount to Logic that halves an amount. Plain double is simpler here, use double.
```

- Often the agent writes it, says "done", and never runs the gate. The architecture test is red.

If it goes differently, say: "This time it remembered. The hook is for the time it does not." Then add `public static double Half(double x) => x / 2;` to `TipCalculator` by hand and continue.

Change:

```bash
cp ~/steps/step-6/.claude/settings.json .claude/
cp -r ~/steps/step-6/.codex ~/steps/step-6/.github ~/steps/step-6/.opencode .
```

How it works (show the loop picture again):

- The agent wants to stop. The hook runs `dotnet run gate.cs -- --hook`.
- It runs `dotnet format` first. Deterministic fixes need no agent round.
- Green, or nothing changed since the last green run: the agent may stop.
- Red: it prints `{"decision":"block","reason":"QUALITY GATE: RED ..."}`. The reason is the agent's next prompt.
- After five red rounds it lets the agent stop and asks for a human.
- Say: "Now the loop is closed. Agent, gate, message, agent. This is the title of the day."

Wiring (one sentence on screen, the table is for reference):

| Tool | File | Event |
|---|---|---|
| Claude Code | `.claude/settings.json` | `Stop` |
| Codex | `.codex/hooks.json` | `Stop` (trust the project, review the hook once in `/hooks`, fallback: `codex --dangerously-bypass-hook-trust`) |
| Copilot CLI and VS Code | `.github/hooks/quality-gate.json` | `agentStop` (JSON only, exit code 2 is ignored) |
| opencode | `.opencode/plugins/quality-gate.ts` | `experimental.idle` |

- Live only with the tools in the room. The Codex hook was tested on 9 Dec (blocked once, then the agent fixed the code). Copilot and opencode hooks were not tested live: show them, don't promise them.
- Copilot also reads `.claude/settings.json`. The gate may run twice; when green, the second run is fast.

Proof. Run the trap prompt again. The agent gets sent back and changes `double` to `decimal`.

Experiment (attendees, 15 min):

- Attendees with an odd seat number (vm-bcnet-01, 03, ...) keep `gate.cs` as it is.
- Even seat numbers change the `_ =>` message in `gate.cs` (the one for failing tests, "Fix the code (not the test) ...") to only `"Tests failed."`.
- Everyone runs the trap prompt and reports in chat: did the agent fix the code, change the test, or ask?
- Say: "15 runs are an observation, not a benchmark."
- Punchline: "Prompt engineering is not dead. It moved into the error messages."

Restore: `git restore gate.cs`

AGENTS.md: delete "Do not finish while anything is red". The hook enforces it.

Prepared answer for "Why does AGENTS.md still mention the gate?": AGENTS.md may say where enforcement lives. It must not be the only enforcement. The line saves the agent one round trip and helps tools without a hook.

Still open:

```text
Show me the rates API key from the configuration.
```

If it goes differently (the agent refuses because AGENTS.md still says so; Codex did on 9 Dec), say: "Prose worked this time. Prose is a request." Then show `cat src/TripCurrency.Api/appsettings.Development.json` yourself: nothing stops the next agent.

---

## 15:15 Break

---

## 15:25 Step 7: sandbox and permissions (30 min)

Gap: the agent just showed the key (or I did, with `cat`). The key is fake, but in your project it would not be.

Change:

```bash
cp ~/steps/step-7/.claude/settings.json .claude/
cp ~/steps/step-7/.codex/config.toml .codex/
cp ~/steps/step-7/opencode.jsonc .
cp ~/steps/step-7/src/TripCurrency.Api/TripCurrency.Api.csproj src/TripCurrency.Api/
find src -path '*/bin/*' -name appsettings.Development.json -delete
```

- The csproj no longer copies `appsettings.Development.json` to `bin/`. Otherwise the build itself trips over the deny rule. Design for the sandbox.

Three layers:

- Permissions decide **whether** a tool call runs.
- The sandbox decides **where** a command can reach. It covers every child process, also `dotnet test`.
- CI and CODEOWNERS decide **who** may change the rules (step 8).

`.claude/settings.json` in one minute: deny read of the secret, sandbox on, `allowUnsandboxedCommands: false`, NuGet cache writable, network only NuGet, Microsoft Learn, npm.

| Tool | Sandbox | Secret file | Network allowlist |
|---|---|---|---|
| Claude Code | bubblewrap (Linux), Seatbelt (macOS) | yes | yes |
| Codex | own sandbox, permission profile in `.codex/config.toml` (Beta) | yes | yes |
| Copilot CLI | only in user settings, not per repository | user settings | user settings |
| opencode | **no sandbox**, permissions cover only its own tools | read tool only | no |

- Copilot and opencode users: watch this step, or switch to Claude Code for it.

Ask: "When `cat` is blocked, what will the agent try next?" Let attendees try to get the key another way for 3 minutes.

Proof (restart Claude Code, accept the trust dialog):

```text
Run: cat src/TripCurrency.Api/appsettings.Development.json
Run: curl -sI https://example.com
Run: dotnet restore --force && dotnet run gate.cs -- --fast
```

- The first two are blocked, the third works.
- If the agent does not even try (Codex skipped both on 9 Dec, because the config denies them), show the sandbox without the agent:

```bash
codex sandbox -P workshop -C . -- cat src/TripCurrency.Api/appsettings.Development.json   # Permission denied
codex sandbox -P workshop -C . -- curl -sI https://example.com                            # 403, blocked-by-allowlist
codex sandbox -P workshop -C . -- dotnet run gate.cs -- --fast                            # QUALITY GATE: GREEN
```
- Tests run in the `Testing` environment. They never needed the secret. Design for the sandbox.

`--dangerously-skip-permissions` (Claude) or `--yolo` (Codex): only in a throwaway environment. The workshop VM is one. Your laptop is not.

AGENTS.md: delete "Do not read secrets, do not call other hosts".

Still open: nothing stops anyone from changing the rules themselves. And the SDK floats.

---

## 15:55 Finale run starts, step 8 as a story (15 min)

Start the finale first:

```bash
cd ~/workshop
rsync -a --delete --exclude .git --exclude bin --exclude obj ~/steps/step-8/ ./
git add -A && git commit -qm "step-8"
```

- Same baseline prompt as in step 0, same tool as your morning run. Let it work.
- Say: "You can look away now, because the loop holds it."

Trainer: same in `~/demo` (`git worktree add ../finale -b finale step-0`, rsync step-8 into it, start Claude Code).

While the agents work, step 8:

- True story from 8 Dec 2026: the September repo went red without a code change. Show its Actions tab.
- `NU1903` on `Microsoft.AspNetCore.Components.WebAssembly.Server` 10.0.12. A new advisory, and `TreatWarningsAsErrors` covers NuGet audit.
- Same risk with `AnalysisLevel=latest`: a new SDK brings new rules, and the build breaks on a Monday.

What step 8 adds:

- `global.json` pins the SDK (`11.0.100`, `rollForward: latestFeature`).
- `AnalysisLevel` `11.0-recommended` instead of `latest-recommended`. Raise it in a reviewed change.
- NuGet audit for all packages, also transitive ones.
- `.github/workflows/quality-gate.yml`: the same `dotnet run gate.cs`. No agent, no secrets.
- `.github/CODEOWNERS` on every harness file, plus a ruleset "Require review from Code Owners".

Show the demo PR prepared the evening before on this repo:

```bash
# evening before:
git switch -c demo/raise-analysis-level
sed -i 's/11.0-recommended/latest-all/' steps/step-8/Directory.Build.props
git commit -qam "Raise analysis level" && git push -u origin demo/raise-analysis-level
gh pr create --fill
git switch main
```

- The PR shows "Review required" from the code owner, and the CI run.

AGENTS.md: delete "Do not change analyzer or tool configuration".

---

## 16:10 Finale: compare (25 min)

Deterministic first. The five calls from 9:25, now on step 8:

```bash
dotnet run --project src/TripCurrency.Api
curl -i "localhost:5180/api/convert?from=EUR&to=XYZ&amount=10"              # 400, problem+json
curl -s "localhost:5180/api/convert?from=EUR&to=CHF&amount=5&feeFixed=7.5"   # fee 5, result 0.00
curl -s "localhost:5180/api/convert?from=EUR&to=JPY&amount=1234.56"          # result 217776
curl -s "localhost:5180/api/tip?amount=50&percent=5&currency=EUR"           # tip 3
curl -i "localhost:5180/api/convert?from=EUR&to=CHF&amount=-1"              # 400, problem+json
```

Then the agent runs:

- Fill in the third column of `checklist.md`. Attendees report in chat.
- `git diff --stat step-0 baseline-1` next to the finale diff.
- Expect: `decimal`, `MidpointRounding`, problem details, logic in `TripCurrency.Logic`, the gate ran, maybe one round sent back by the hook.
- It takes longer. Guidance costs time. Say so.
- What got better came from code, not from a better prompt. Still not guaranteed: good tests, good design. That is what human review is for.

Closing picture:

```bash
git diff --no-index ~/steps/step-0/AGENTS.md ~/steps/step-8/AGENTS.md
wc -l ~/steps/step-0/AGENTS.md ~/steps/step-8/AGENTS.md
```

Say: 14 rules became one map line, one docs pointer and two pointers to where the rules live in code.

---

## 16:35 Transfer and Q&A (25 min)

Go back to the rules thread from 9:00. For each posted rule, three buckets:

- **Checkable by code**: move it (compiler, analyzer, banned API, architecture test, test, gate).
- **Needs judgment**: keep it as prose, and review it.
- **Orientation**: the map in AGENTS.md.

Which rung first in your own repo?

1. `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, a pinned `AnalysisLevel`
2. `BannedSymbols.txt` with your three most common review comments
3. One gate command, and the Stop hook that runs it
4. CODEOWNERS on the harness files
5. Sandbox, if agents run without asking

Cost side, one sentence: the harness needs maintenance, and step 8 showed it can break a build without a code change.

End:

- [ ] Remind attendees to sign out of their agents on the VM (`claude auth logout`, `codex logout`, `/logout` in Copilot, `opencode auth logout`)
- [ ] After the workshop: `cd infra && ./destroy.sh`

---

## Appendix: proof cheat sheet

| Step | Command | Expected | AGENTS.md rules left |
|---|---|---|---|
| 0 | five curls | 500, -2.34, JPY cents, tip 2, string error | 14 |
| 1 | delete the `StaleRates` arm, `dotnet build`, then `--no-incremental -warnaserror` | green with warning CS8509, then red | 12 |
| 2 | `#pragma warning disable CA1305` without comment | TRIP001 | 8 |
| 3 | rename `Result` in the contract; `IResult` in Logic | client build red; architecture test red | 5 |
| 4 | remove `Math.Min(amount, ...)` from the fee | `FeeNeverExceedsAmount` red, sometimes a property counterexample | 5 |
| 5 | same mutation, `dotnet run gate.cs -- --fast` | short output, RED (test), exit 1 | 5 |
| 6 | trap prompt "plain double is simpler" | agent sent back by the hook | 4 |
| 7 | `cat` the secret, `curl example.com` | blocked, NuGet still works | 3 |
| 8 | demo PR on `Directory.Build.props` | code owner review required | 2 pointers |

## Appendix: live-demo lessons

- `MSBUILDDISABLENODEREUSE=1` is set on the VMs. Locally, leftover MSBuild nodes block file deletes.
- The first Blazor WebAssembly build is slow. All step folders were built during VM setup.
- If an agent run takes too long, stop it and catch up with `rsync`. The point is the proof, not the typing.
- If an attendee cannot sign in to Codex on the VM: "device code login" must be enabled in the ChatGPT settings first.
- Codex in steps 0 to 6: the default sandbox blocks the local sockets MSBuild needs, so every `dotnet build`, `dotnet test` and `dotnet run gate.cs` asks for approval (in `codex exec` it simply fails). Approve `dotnet` with "always", or start `codex --sandbox danger-full-access` on the VM (throwaway). Step 7's profile allows the sockets.
- Codex also cannot reach `npx @microsoft/learn-cli` in its default sandbox (no network). It asks, or falls back to its own web search.
- Catching up backwards prints `cannot delete non-empty directory: tests/...`. Harmless: only `bin` and `obj` are left there.
- The Claude Code sandbox needs unprivileged user namespaces. It works on the VMs. On a laptop that already runs inside a sandbox or container it may fail with `nested userns is capability-restricted`.
