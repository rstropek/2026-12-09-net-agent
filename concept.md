# Concept: Loop Engineering for .NET, from prose to code

Workshop concept for **"Hands-on-Workshop: KI mit Claude Code, OpenAI Codex und GitHub Copilot"**,
betterCode() .NET 11.0 (iX, dpunkt.verlag, IT-Visions), online, **9 December 2026, 9:00–17:00**.
Audience: C# and .NET developers with basic .NET experience. Format promise from the event page:
*"keine Folien, nur Code"*; attendees code along or watch and ask.

This document describes what we build in this folder and why. It merges two earlier pieces:

| Source | What we take |
|---|---|
| [`../2026-09-dotnet-ai-infoday`](../2026-09-dotnet-ai-infoday/storybook.md) + [rstropek/trip-currency-agent-demo](https://github.com/rstropek/trip-currency-agent-demo) (60 min, Sep 2026) | The **story** (TripCurrency), the **messaging** (stochastic agent + deterministic tools, loop engineering, grounding in current docs, the harness is code, layered security), most of the code |
| [`../2026-11-26-rust`](../2026-11-26-rust/storyboard.md) (betterCode() Rust, Nov 2026) | The **core thesis** and the **workshop format**: a poor start, a ladder of rungs from prose to determinism, AGENTS.md shrinks with every rung, the same baseline task at the start and at the end, one self-contained folder per step |

## 1. Core message

One sentence for the day, carried over from the September talk:

> **A coding agent is a stochastic problem solver. It becomes a productivity turbo the moment you
> surround it with deterministic tools that check its work.**
> "Prompt Engineering ist tot, wir sind jetzt Loop Engineers."

The Rust workshop's thesis makes this concrete and turns it into the plan for the day:

> **"Eine Coding-Guideline, die sich per Code prüfen lässt, aber in AGENTS.md steht, ist ein Bug."**
> Motto: *Deterministic Tools Rulez.*

Supporting messages, each tied to a step (section 4):

1. **Prose is a request, not a contract.** AGENTS.md rules get skipped, forgotten, pushed out of
   context. Every rule that a compiler, analyzer, test or script can check moves into code, and its
   line in AGENTS.md is deleted. At the end AGENTS.md is a **map, not a rulebook**.
2. **The error message is a prompt.** `CS8509` names the missing union case, a banned API message
   names the replacement, the gate's last line says what to do next. Text a tool returns at the
   moment of failure is read more reliably than a rule at the top of AGENTS.md.
3. **Don't use an agent for deterministic work.** `dotnet new`, `dotnet format` and the gate script
   are faster, cheaper and the same every time. Agents are for work that needs judgment.
4. **Grounding beats training data.** C# 15 and .NET 11 are newer than most models' training data.
   Give the agent a tool to read current docs instead of pasting docs into the prompt.
5. **The harness is code.** Analyzer settings, banned APIs, architecture tests, the gate, hooks,
   sandbox settings: versioned, reviewed, and mostly written by the agent itself.
6. **Security is layered.** Permissions decide *whether* a command runs, the sandbox decides
   *where* it can reach, CI and CODEOWNERS decide *who* may change the rules.
7. **Compare, don't guess.** The same task before and after the harness, compared with one
   checklist. No benchmarks: the comparison is the attendees' own runs in the room.
8. **Be honest about the limits.** Some things code cannot replace: whether tests are good, whether
   the design is good. That is what human review is for, and the harness tells reviewers where to look.

**The tools are interchangeable, the loop is not.** Claude Code, Codex and GitHub Copilot all
read instructions, run commands, call skills and can be stopped by hooks. Each rung is
built so that it works in the **build** first (every tool benefits) and is wired into
the **agent** second (per-tool configuration, shown side by side).

## 2. The story: TripCurrency

Same app as in September: a holiday-trip currency converter.

- **Logic**: seeded rate table with an "as of" date, converter with bank fees (percent plus fixed),
  quick conversions for typical cash amounts, tip helper, stale-rate warning.
- **Api**: Minimal API under `/api`, hosts the client.
- **Client**: Blazor WebAssembly, one page.
- **Contracts** (new): request/response types shared by Api and Client. In September the Client
  mirrored the Api's contracts by hand; the Rust workshop's `contracts` crate is the better design
  and gives step 3 its "the contract exists twice" flaw.

Why this domain works for the thesis: money (`decimal` vs `double`, rounding modes), time
(`DateTime.Now` vs `TimeProvider`), culture (`1,50` vs `1.50` matters to a German-speaking
audience), external data (rates provider with an API key, which gives the security step a secret
to protect) and invalid input (unknown currency codes). Every one of these is a rule that
starts as prose and ends as code.

### The poor start (step 0)

Not the empty folder of September, but the Rust workshop's idea: the app exactly as a quick
prompt produces it. It builds, the one test is green, the default analyzers say nothing,
and AGENTS.md holds about a dozen prose rules that the code already violates.

| Flaw in step 0 | Fixed in |
|---|---|
| Money as `double`, `Math.Round(x, 2)` (banker's rounding by default) | 1 |
| `rates[code]` throws `KeyNotFoundException` for unknown codes → 500 | 1 |
| Errors as plain strings (`Results.BadRequest("unknown currency")`) | 1 |
| `DateTime.Now` in the stale check, culture-dependent formatting | 2 |
| Logic inside the endpoint lambdas; Client duplicates the JSON shapes | 3 |
| One happy-path test | 4 |
| No single QA command, nothing forces QA | 5, 6 |
| Agent can read `appsettings.Development.json` with the rates API key and reach any host | 7 |
| Nobody guards the rules; SDK and analysis level float | 8 |

### The baseline task

The A/B feature prompt from September becomes the Rust workshop's baseline task:

> Add a feature: converted amounts can be rounded to the local coin denominations of the target
> currency (for example CHF 0.05, JPY 1, EUR 0.01), configurable per currency in the rate table.
> Expose it as an optional `round=true` query parameter on /convert. Add unit and API tests.

It runs **twice on step 0** (two fresh sessions, ideally two different tools) and **once on the
final step**. Attendees fill in the same checklist for each run:

| Check | Step 0, run 1 | Step 0, run 2 | Final step |
|---|---|---|---|
| `decimal` throughout, explicit `MidpointRounding`? | | | |
| Unknown currency / missing denomination handled? | | | |
| Errors as `application/problem+json`? | | | |
| Logic in Logic, not in the endpoint? | | | |
| New `DateTime.Now`, culture-dependent formatting? | | | |
| Tests beyond the happy path? | | | |
| Did the agent run format, build and tests before it stopped? | | | |

## 3. Format: the step loop

Taken from the Rust workshop. Every step follows the same five beats:

1. **Gap**: show what is still possible, by hand or with an agent.
2. **Change**: add exactly one rung (agent does it where it is judgment work, script where it is not).
3. **Proof**: one command that now fails where it was silent before. Undo afterwards (`git restore .`).
4. **AGENTS.md**: delete the prose lines that code now enforces. Show the diff.
5. **Still open**: the gap that leads to the next step.

Every state is a complete folder, `steps/step-0` … `steps/step-8`, each with its own AGENTS.md.
Attendees copy `step-0` **outside this repository** (an agent started inside would read the
finished state's instructions), catch up from the next folder when they fall behind, and spend
their time on gap and proof, not on typing.

## 4. The ladder

| Step | Rung | .NET mechanism | Proof (fails now) | AGENTS.md rules deleted |
|---|---|---|---|---|
| 0 | Poor start | One web project, logic in endpoints, ~14 prose rules | Everything green, app misbehaves (`curl` with `XYZ`, with fee > amount, with `de-AT` culture) | – |
| 1 | **Types** | `decimal`, `CurrencyCode` value type parsed at the boundary ("parse, don't validate"), **C# 15 `union ConversionResult(Converted, UnknownCurrency, StaleRates)`**, `TypedResults` with `Results<Ok<T>, ValidationProblem>`, nullable as errors | Remove a `switch` arm → `CS8509 … the pattern 'StaleRates' is not covered` | ProblemDetails, validate codes. Honestly not yet `decimal` and rounding: the code is right, but nothing stops the next `double` |
| 2 | **Analyzers** | `Directory.Build.props` (`AnalysisMode`, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`), `.editorconfig`; **banned APIs via config** (`BannedSymbols.txt`: `DateTime.Now` → "use TimeProvider"); custom Roslyn analyzer (TRIP001 from September) only as "when config is not enough", e.g. suppressions without justification | `DateTime.Now` → `RS0030` with the replacement in the message; `#pragma warning disable` without justification → `TRIP001` | rounding (`Math.Round` without `MidpointRounding` is banned), `TimeProvider`, culture, suppressions |
| 3 | **Architecture** | Projects `Logic`, `Contracts`, `Api`, `Client`; project references are the compiler-enforced layering; **ArchUnitNET** closes the gap (`dotnet add reference`, `FrameworkReference` to ASP.NET Core in Logic); Central Package Management | Agent adds an ASP.NET Core reference to Logic → build green, architecture test red | `decimal` (an ArchUnitNET rule: `BannedSymbols.txt` cannot ban a type in declarations, verified), layering, shared contracts |
| 4 | **Tests** | xUnit unit tests, API tests on `WebApplicationFactory` with `FakeTimeProvider`, **property-based tests** (invariants: fee capped at amount, result never negative, rounding idempotent), one Playwright e2e test | A naive change with a justified suppression survives analyzers, property test finds a counterexample | "write tests for edge cases" (honestly: only partly) |
| 5 | **One command** | Quality gate as a **C# file-based app** (`dotnet run gate.cs`, `--fast`), cross-platform, replaces September's bash script; last line `QUALITY GATE: GREEN/RED`; a `/qa` skill that calls it | Break something, gate exits non-zero | the list of commands becomes one line |
| 6 | **Stop hook** | The agent may only stop when the gate is green: Claude Code `Stop` hook, Codex `Stop` hook, Copilot equivalent (verify); hook runs `dotnet format` itself first | Trap task ("plain `double` is simpler") → agent is sent back; then change the hook message to "fix the code, not the rules" and compare | "don't finish while red" |
| 7 | **Sandbox and permissions** (new compared to Rust) | Claude Code sandbox (network allowlist: NuGet, Learn; deny read of secrets), Codex sandbox modes, Copilot tool approvals; permission modes; `--dangerously-skip-permissions` only in a throwaway container | `curl example.com` and `cat appsettings.Development.json` blocked; NuGet restore still works | "don't read secrets, don't call other hosts" |
| 8 | **CI and review** | GitHub Actions runs the same gate (no agent, no secrets); `global.json` pins the SDK and `AnalysisLevel` is pinned (a new SDK brings new rules); NuGet audit; CODEOWNERS + ruleset on every harness file | PR touching `Directory.Build.props` requests a code-owner review; and the real story from 8 Dec 2026: the September repo went red without a code change (NU1903 on `WebAssembly.Server` 10.0.12) | "don't change analyzer or tool config" |
| Finale | Baseline task again | Same prompt on step 8, interactive | Checklist comparison | – |

Docs grounding is not its own step but enters in **step 1**: the agent is asked to introduce a
C# 15 union. Models trained before C# 15 may not know the syntax; that is the moment to add
**one line to AGENTS.md**, no skill:

```markdown
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).
```

Why no skill: one `--help` call teaches the agent the whole interface (`search`, `fetch <url>
--section <heading>`, `code-search --language csharp`). The skill that `mslearn setup` generates
(~460 words, checked 8 Dec 2026) adds mostly generic retrieval advice that current models follow
anyway. The AGENTS.md line carries the part that matters, *when* to look something up, works in
every tool without per-tool copies, and fits "AGENTS.md is a map". Node.js 22+, no sign-in;
[docs](https://learn.microsoft.com/en-us/training/support/mcp-cli). Verified 8 Dec 2026:
`search "C# 15 union types"` returns *What's new in C# 15*.

### AGENTS.md: before and after

Step 0 starts with roughly these prose rules (final wording in step 0's folder):

1. Use `decimal` for money. 2. Round with `MidpointRounding.AwayFromZero`. 3. Return errors as
RFC 9457 Problem Details. 4. Validate currency codes. 5. Never use `DateTime.Now`; inject
`TimeProvider`. 6. Format numbers with the invariant culture in the API. 7. Every warning
suppression needs a justification. 8. Logic must not depend on ASP.NET Core. 9. Api and Client
use the same contracts. 10. Write tests for edge cases. 11. Run format, build and tests before
you finish. 12. Do not finish while anything is red. 13. Do not read secrets or call hosts other
than NuGet and Microsoft Learn. 14. Do not change analyzer or tool configuration.

Step 8 ends like the Rust workshop: one orientation line, a pointer to the Learn CLI, and two rules:

```markdown
.NET 11 solution: `Api` (Minimal API, hosts `Client`) → `Logic`; `Api` and `Client` share `Contracts`.
For .NET 11, C# 15 or anything newer than your training data, check the docs with
`npx @microsoft/learn-cli` (run `--help` once to see the commands).

- Before you finish: `dotnet run gate.cs` must end with `QUALITY GATE: GREEN`. A Stop hook enforces this.
- Analysis, architecture and test rules live in code (`Directory.Build.props`, `.editorconfig`,
  `BannedSymbols.txt`, `tests/`), not here. If a rule blocks you, fix the code; changes to
  those files need a human review.
```

No `CLAUDE.md`: current Claude Code reads `AGENTS.md` itself (checked 8 Dec 2026 with 2.1.339), so
all tools read the same file.

## 5. Several tools, one loop

The event title names three tools. The workshop's position: **the harness lives in the build,
so it is the same for all three; only the wiring differs.** Each step shows the wiring as a small
side-by-side table. Claude Code is the primary demo tool (that's what the material is tested
against); Codex and Copilot appear at every agent moment, at least once live.

| Concern | Claude Code | Codex | GitHub Copilot | opencode |
|---|---|---|---|---|
| Instructions | `AGENTS.md` | `AGENTS.md` | `AGENTS.md` (also `.github/copilot-instructions.md`) | `AGENTS.md` |
| Skills | `.claude/skills/qa` symlink → `.agents/skills/qa` | `.agents/skills/` | `.agents/skills/` | `.agents/skills/` |
| Stop hook | `Stop` in `.claude/settings.json` | `Stop` in `.codex/hooks.json` (trusted project, hook reviewed in `/hooks`) | `agentStop` in `.github/hooks/*.json`; JSON `decision: block` only, exit code 2 is ignored; also reads `.claude/settings.json` | V2 plugin `.opencode/plugins/*.ts`, `experimental.idle` hook |
| Sandbox | `sandbox` in `.claude/settings.json` (bubblewrap/Seatbelt) | permission profile in `.codex/config.toml` (Beta), network proxy allowlist | sandbox exists, but only in user settings, not per repo | no sandbox; `permissions` cover only opencode's own tools |

opencode is not in the event title. It earns its place twice: it shows that the loop works
with any model (the "tools are interchangeable" message), and with an API key it lets attendees
without a subscription take part (see section 8).

Installed on the instructor machine today: Claude Code 2.1.339, Codex CLI 0.174.0, opencode 2.4.5.
**The Copilot CLI is not installed yet** (`/usr/bin/copilot` is only the VS Code shim). Attendees who work locally rather than on a workshop
VM will mostly use Copilot in Visual Studio or VS Code agent mode, so that surface is shown at
least once as well.

## 6. Timing (9:00–17:00)

| Time | Content |
|---|---|
| 09:00 | Welcome, thesis and the loop picture, connect to the VMs, sign in, `dotnet run doctor.cs`, rules thread (attendees post three rules of their own) |
| 09:25 | Step 0: poor start, baseline task (trainer runs the same tool twice in parallel, attendees add their tools), checklist |
| 10:05 | Stand-up break (5 min) |
| 10:10 | Step 1: types, C# 15 unions, docs grounding |
| 10:45 | Break |
| 11:00 | Step 2: analyzers and banned APIs |
| 11:40 | Step 3: architecture |
| 12:30 | Lunch (step 4 prompt runs on the trainer machine) |
| 13:30 | Step 4: tests, property tests, hands-on: one more invariant |
| 14:10 | Step 5: one command (`gate.cs`, `/qa`) |
| 14:30 | Step 6: Stop hook, the climax; attendees compare gate messages |
| 15:15 | Break |
| 15:25 | Step 7: sandbox and permissions |
| 15:55 | Finale run starts on step 8; step 8 told as a story while it runs (demo PR prepared the evening before) |
| 16:10 | Finale: the five step-0 curls on step 8, then compare checklists, AGENTS.md diff as the closing picture |
| 16:35 | Transfer (rules thread sorted into three buckets) and Q&A |

Didactic review (Fable, 8 Dec 2026) is applied in `storybook.md`: prediction before every proof, an
optional "break it" beat, prepared lines for runs that go differently, baseline runs kept on
branches, a deterministic bookend in the finale, and a longer step 6.

Cut order if time runs short: step 4's e2e part (show, don't run), step 8 to instructor demo
only, the Codex/Copilot repetition of an agent moment.

## 7. What we create in this folder

```text
2026-12-09-net-agent/
  concept.md        this document
  storybook.md      instructor checklist: per step gap, change (with prompts), proof, AGENTS.md diff,
                    still open, per-tool wiring, timing, fallback
  README.md         attendee entry point: prerequisites, how to start, how to catch up
  steps/
    README.md       start (copy outside the repo), catch up (rsync), diff between steps
    step-0/ … step-8/
                    each a complete solution: TripCurrency.slnx, src/, tests/, AGENTS.md,
                    doctor.cs, Directory.Build.props (empty in step 0, see below);
                    from step 5 gate.cs; from step 6 hook configs for all three tools;
                    from step 7 sandbox settings; from step 8 .github/ and global.json
  infra/            workshop VMs on Azure (section 8): config.sh, main.bicep, cloud-init.yaml,
                    deploy.sh, verify.sh, destroy.sh, README.md; credentials/ git-ignored
```

Design decisions behind the layout:

- **No finished solution in the repository root**, unlike the Rust repo. MSBuild walks up the
  directory tree for `Directory.Build.props`, `global.json` and `.editorconfig`, and Codex walks
  up for `AGENTS.md`. A finished harness in the root would leak into every step folder. The final
  state is `steps/step-8`. Every step folder still gets its own (possibly empty)
  `Directory.Build.props` and an `.editorconfig` with `root = true` as a stop marker.
- **C# file-based apps instead of bash/just** (`doctor.cs`, `gate.cs`). The workshop VMs are
  Linux, but attendees take the pattern home to Windows and Visual Studio, and some will work
  locally anyway. Hook scripts call `dotnet run gate.cs`.
- **The September repo stays untouched** as the record of that talk. We copy code from its
  `step-10` tag and rework it.

## 8. Workshop VMs

Every attendee gets a prepared Ubuntu VM on Azure, plus one trainer VM (`vm-…-00`). Working
locally stays possible, but the VM is the default path.

**Why**

- **No setup hour.** The event page only asks for "die neuesten Versionen von .NET und Visual
  Studio oder Visual Studio Code". Online attendees on company laptops often lack .NET 11, may
  not be allowed to install agent CLIs, or are on Windows. On a VM everyone starts from the
  same state at 9:00.
- **Step 7 becomes hands-on.** The Claude Code sandbox on Ubuntu needs bubblewrap, socat and the
  AppArmor fix from the September storybook. Cloud-init does that once; on attendees' own
  machines the sandbox would be an instructor demo only.
- **The VM is part of the security story.** The concept says permission checks may only be
  skipped in a throwaway environment. A personal VM that is deleted after the workshop is
  exactly that, and attendees can try `--dangerously-skip-permissions` and the sandbox
  without risk to their own machine.
- **Same versions and paths everywhere.** Hooks, gate and Playwright behave identically; the
  NuGet cache and the first Blazor WebAssembly build are warmed during setup.
- **Fallback for blocked networks.** code-server behind Caddy (HTTPS with Let's Encrypt) works
  when a company network blocks SSH.

**Basis:** `infra/` from [rstropek/2026-claude-ws](https://github.com/rstropek/2026-claude-ws)
(also used in `../2026-12-claude/infra`): Bicep deployment stack with the Azure Verified Modules,
one VM per attendee with public IP and DNS name, cloud-init provisioning, `deploy.sh` with
quota check, generated passwords, automatic retry of VMs that fail OS provisioning, and German
credential handouts (`credentials/*.md`, `*.csv`), `verify.sh` per VM, `destroy.sh`.

**Changes compared to that setup**

| Area | Change |
|---|---|
| Remove | PostgreSQL (TripCurrency has no database) and port 5432; the per-VM `.env` with demo logins; `npm ci` and DB migration of the Next.js starter; probably the mitmproxy demo |
| Keep | git, gh, Node.js LTS via nvm (22+ required by the Microsoft Learn CLI; also for npm-installed CLIs), Claude Code, code-server + Caddy, build tools, jq, ripgrep, tmux |
| Add | `npm i -g @microsoft/learn-cli` (`mslearn doctor` in `verify.sh`); .NET 11 SDK (`dotnet-install.sh --channel 11.0`, on `PATH` for the admin user); Codex CLI; GitHub Copilot CLI; opencode; bubblewrap, socat and the AppArmor profile for the sandbox; Playwright for .NET (browsers installed with `dotnet playwright … install --with-deps chromium` from the built e2e project, because the browser revision must match the NuGet package) |
| Starter | `steps/step-0` → `~/workshop` as its own git repo with tag `step-0`; all step folders → `~/steps` for catching up; one build of `step-8` during setup to fill the NuGet cache. The workshop repository must be public on GitHub before deploying. |
| Ports | 22, 443 (code-server), 8443 → a fixed local API port (set in the launch profile) instead of Next.js's 3000; 80/8080 free for experiments |
| VM size | `Standard_D4s_v5` (4 vCPU, 16 GB) instead of `D2s_v5`: Blazor WebAssembly builds and leftover MSBuild worker nodes are tight on 8 GB |
| `verify.sh` | Also checks `dotnet --list-sdks`, `codex`, `copilot`, `opencode`, a bubblewrap test (`bwrap … --unshare-net -- true`) and that `~/workshop` builds |
| Handout | Adds how to connect with VS Code Remote-SSH and how each agent signs in over SSH (device code flows) |

**To check while building:** current install commands for Copilot CLI (probably
`npm i -g @github/copilot`) and opencode (install script); how Codex signs in without a local
browser; whether the C# extensions are available in code-server (Open VSX). If not,
VS Code with Remote-SSH is the recommended editor and code-server is only the fallback.

**Signing in.** Every attendee signs in to the agents with their own account on the VM. That
has consequences that the welcome mail and the handout must state:

- Company GitHub or Copilot credentials end up on a machine run by the trainer. Some companies
  do not allow that; some Copilot Business/Enterprise policies switch the Copilot CLI off.
  Attendees sign out at the end; `destroy.sh` deletes all VMs right after the workshop.
- Attendees without any subscription: opencode with a trainer-provided API key, one key per VM
  with a spending limit, written to the VM during provisioning and revoked after the workshop
  (open decision, section 13).

**Timing.** Adapting the scripts and one test deployment: about 1–2 hours. A full deployment
takes about 5 minutes, then 10–15 minutes of cloud-init per VM. Deploy the evening before, run
`verify.sh`, rebuild broken VMs with `deploy.sh -r`. Let's Encrypt allows about five
certificates per hostname per week, so no more than four full redeployments a week.

## 9. Technical baseline

- **.NET 11 SDK, `net11.0`, C# 15.** Verified on this machine (SDK 11.0.100, runtime 11.0.0):
  a `union` compiles, and a missing case in a `switch` expression is error `CS8509`, naming
  the missing case type.
- Why not stay on .NET 10: the event is ".NET 11.0", the page asks for "die neuesten Versionen
  von .NET", and attendees with only the .NET 11 SDK cannot run `net10.0` tests (no .NET 10 runtime).
- All packages on current versions with a clean NuGet audit. Verified today: the September repo
  fails restore with NU1902/NU1903 because `TreatWarningsAsErrors` also covers NuGet audit.
  That stays in as the story of step 8, not as a surprise during setup.
- To check while building: what `dotnet new xunit` ships in SDK 11 (xUnit v3 / Microsoft Testing
  Platform changes `dotnet test` flags); whether the `Microsoft.CodeAnalysis` pin for the custom
  analyzer is still needed; the banned-API analyzer package name and message format; whether
  C# has a built-in rule for suppressions without justification (otherwise a small custom
  analyzer, which is the "when config is not enough" example); property-testing library
  (CsCheck or FsCheck) on .NET 11.

## 10. Attendee prerequisites

Minimal on purpose, because the workshop is tomorrow and attendees received only the
event page's list. Two paths:

**On a workshop VM (default)**

- An SSH client, or only a browser (code-server); VS Code with the Remote-SSH extension recommended
- An account for at least one coding agent (Claude Code, Codex, GitHub Copilot) that they are
  allowed to use on a machine outside their company, or the trainer-provided opencode key

**Locally (for those who prefer it or may not use the VM)**

- .NET 11 SDK, git, Visual Studio or VS Code
- At least one coding agent, signed in: Claude Code, Codex, GitHub Copilot (agent mode) or opencode
- Optional: Node.js 22+ (for the Microsoft Learn CLI via `npx @microsoft/learn-cli`), Docker or WSL (to try the sandbox
  on Windows); Playwright browsers only if they want to run the e2e test themselves

`dotnet run doctor.cs` in step 0 checks all of this and prints `ok` / `MISSING` per item. On the
VMs it is green from the start; `verify.sh` has already run the same checks.

## 11. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Scope: nine steps for one day, built in one evening | Build the final state first (from September's `step-10`), then derive earlier steps by removing rungs. Must-haves listed in section 12. |
| Live agent runs are slow or go wrong | Each step folder is the fallback; Blazor/Playwright first builds pre-warmed; `MSBUILDDISABLENODEREUSE=1` (lesson from September) |
| Tool parity unverified (Codex/Copilot/opencode hooks, skills, sandbox) | Verify against current docs while building; where a tool lacks a feature, say so on screen, which reinforces "put it in the build first" |
| Sandbox on Linux needs the AppArmor fix | Cloud-init applies it on every VM and `verify.sh` tests it; the instructor machine is prepared as in September; local Windows users get the WSL/container hint |
| Attendees on Windows | Workshop VMs; for local work no bash in the attendee path, C# file-based apps, e2e optional |
| Azure: quota, failed VM provisioning, Let's Encrypt limits | `deploy.sh` checks quota before deploying and retries failed VMs; deploy the evening before; at most four full redeployments per week; single VMs rebuilt with `deploy.sh -r` |
| Attendees may not use company accounts on an external VM | Say so in the welcome mail; local path stays supported; opencode key as fallback |
| VM setup depends on the public workshop repo | Push `steps/` before deploying; `deploy.sh` checks anonymous reachability of the repo |
| Model may solve the baseline well on step 0 already | Say it out loud, as in the Rust workshop: the point is that nothing forces it, and the two runs rarely match |

## 12. Build plan for today

Must have before 9:00 tomorrow:

1. `steps/step-8`: final state on .NET 11, gate green, hooks and sandbox for Claude Code working,
   Codex wiring tested once.
2. `steps/step-0`: the poor start, with the long AGENTS.md and the flaw table reproducible.
3. `storybook.md` with every prompt, proof command and AGENTS.md diff.
4. Steps 1–7 derived and each gate-checked (`dotnet build` / `dotnet run gate.cs`).
5. `infra/` adapted, one test VM deployed and verified, then all VMs deployed the evening before
   and `verify.sh` green. Order matters: step 0 and the step folders must be pushed to the public
   repository before the VMs are deployed, because cloud-init clones them at boot.

Nice to have: a GitHub repo
with the ruleset for the step-8 demo (the September repo's CI can serve as fallback); README for
attendees with the catch-up commands.

## 13. Open decisions (with recommendation)

| Question | Recommendation |
|---|---|
| Language of material | Code, AGENTS.md, prompts in English (as September and Rust); narration German |
| Keep the Blazor client? | Yes, from step 0 on with its own copy of the contracts (it motivates `Contracts` in step 3 and the e2e test in step 4); first build pre-warmed on the VMs |
| Custom Roslyn analyzer (TRIP001) | Keep, but demoted: banned APIs via config first, custom analyzer as the "when config is not enough" example in step 2 |
| A/B experiment from September | Replaced by the baseline/finale comparison |
| Which tool for live agent moments | Claude Code primary; every agent moment repeated once with Codex, Copilot or opencode when time allows |
| Workshop VMs or local only? | VMs as the default, local as the supported alternative (section 8) |
| Number of VMs | Ask the organizers (iX/dpunkt) for the attendee count today; add two spare VMs |
| How credentials reach online attendees | Personal message through the organizers' channel (email or event chat), never one shared list |
| opencode with trainer-provided API keys? | Yes if attendees without a subscription are expected: one key per VM with a spending limit, revoked after the workshop. Provider and budget still to decide |
| VM size | `Standard_D4s_v5`; fall back to `D2s_v5` only if quota is short |
| Keep the mitmproxy demo from the Claude workshop? | No; not part of this concept. Possible extra in step 7 if time allows |

### Decided (8 Dec 2026)

| Question | Decision |
|---|---|
| Repository | `rstropek/2026-12-09-net-agent`, **public**; commit and push to `main` at every milestone |
| Number of VMs | 15 attendees + 1 trainer = 16 VMs, `vm-bcnet-00` (trainer) … `vm-bcnet-15` (64 of 65 DSv5 vCPUs in swedencentral) |
| Azure | Same subscription, region and DNS scheme as `2026-claude-ws`; only the VM name prefix changes to `vm-bcnet` |
| opencode keys | **No** trainer keys. opencode is installed on the VMs; attendees bring their own account or key |
| CLIs on the instructor machine | opencode v2.4.5 is already installed (`opencode2` is only a wrapper); install the Copilot CLI (`/usr/bin/copilot` is just the VS Code shim) |
| Scope | Full scope as in section 12, no cut list up front |
| Benchmarks | **None**, neither before nor during the workshop: no headless baseline runs, no `metrics/` folder. The finale compares the attendees' own runs with the checklist |
| CODEOWNERS ruleset (step 8) | On the workshop repo itself |
| Storybook language | English; narration German; attendee README and VM handouts German |
| Storybook style | A checklist for the trainer, not prose to read: bullet points for talking points, commands, code and prompts ready to copy. Plain English (the trainer is not a native speaker), no idioms, no em-dashes, colons only where they add real value |
| Parallel work | Background subagents for independent parts (infra, steps 1–7) |
| Currency of .NET facts | Anything new or uncertain (.NET 11, C# 15, SDK/test platform flags, analyzers, package names) is checked with the Microsoft Learn CLI while building, not taken from training data; non-Microsoft libraries against their official docs and NuGet |

## 14. Status (8 Dec 2026, evening)

Built and pushed to `rstropek/2026-12-09-net-agent`:

- `steps/step-0` … `steps/step-8`. Steps 0 to 4 build and test green; steps 5 to 8 pass
  `dotnet run gate.cs -- --fast`; step 8 also passes the full gate with the Playwright test.
- Every proof in `storybook.md` was run once: CS8509 (step 1), RS0030/CA1305/TRIP001 (step 2),
  architecture test red with a build that is green (step 3), CsCheck counterexample (step 4),
  gate RED (step 5), gate hook JSON on stdout (step 6).
- `gate.cs --hook` prints `{"decision":"block","reason":…}`, the one format Claude Code, Codex and
  Copilot all accept; it formats first, skips when nothing changed since the last green run,
  and lets the agent stop after five red rounds.
- Tests run in a `Testing` environment, so the sandbox can deny `appsettings.Development.json`.
- `infra/`: test VM `vm-bcnet-00` deployed, `verify.sh` all OK, gate GREEN on the VM.
- `storybook.md`, `steps/README.md`, `README.md` (German).

Not verified with a live agent run (no paid runs so far): the hooks in Codex, Copilot and
opencode, the Codex permission profile from a project `.codex/config.toml`, and the Claude Code
sandbox with `dotnet restore` against the NuGet allowlist.

Still to do:

1. Deploy VMs 01 to 04 (`deploy.sh -r … -n 4`), `setup-workshop.sh` on vm-00, `verify.sh`.
2. One short live run per tool for the Stop hook (step 6) and the sandbox (step 7).
3. Ruleset with "Require review from Code Owners" on this repo for the step-8 demo.
