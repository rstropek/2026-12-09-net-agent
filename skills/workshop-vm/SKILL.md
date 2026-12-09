---
name: workshop-vm
description: How the "Loop Engineering for .NET" workshop VMs work. Covers connecting with VS Code Remote-SSH, plain SSH or code-server in the browser, signing in to Claude Code, Codex, GitHub Copilot CLI and opencode on a VM without a browser, tmux, the installed tools (.NET 11 SDK, Node/nvm, Microsoft Learn CLI, Playwright, bubblewrap sandbox, gh, pwsh), open ports and URLs, ~/workshop and ~/steps, catching up to a later step, and per-VM credentials. Use this skill whenever a workshop attendee asks how to connect to or work on their workshop VM, has SSH, login or sign-in trouble, wants to run or open the TripCurrency app, asks about ports, URLs, passwords or what is installed, or wants to catch up to a step. Also use it whenever you are running on a workshop VM yourself (/opt/workshop/READY exists), even if the user just says "my VM", "the workshop machine" or "the server".
---

# Workshop VM

Every attendee of the workshop "Loop Engineering for .NET, from prose to code" (betterCode() .NET
11.0) gets their own Ubuntu 24.04 VM in Azure. The VMs are named `vm-bcnet-01` to `vm-bcnet-15`,
the trainer uses `vm-bcnet-00`. A VM is a trusted, throwaway environment: `sudo` works without a
password, and everything is deleted right after the workshop. Attendees can experiment freely.

## Where am I?

This skill is read by agents in two places. Check first:

```bash
test -f /opt/workshop/READY && echo "on the workshop VM"
```

- **On the VM** (file exists): you are most likely helping with the code in `~/workshop`. Read
  the shared sections and [On the VM](#on-the-vm). Skip *From the laptop*.
- **Not on the VM**: you are on the attendee's own machine (Windows, macOS or Linux). Your job is
  getting them onto their VM. Read the shared sections and [From the laptop](#from-the-laptop).

## Credentials

Host name, SSH user and SSH password come from a personal handout that the organizers send to each
attendee. They differ per VM. Never guess or invent them. On the laptop, ask the attendee to look
them up in their handout. Use these placeholders:

| Placeholder | Meaning |
|---|---|
| `<host>` | Full DNS name of the VM, like `bcnet-07-xxxxxx.swedencentral.cloudapp.azure.com` |
| `<user>` | SSH user, `dev` |
| `<ssh-password>` | SSH password, also the code-server password |

Don't write real passwords anywhere persistent (files, commits, agent memory). They only live as
long as the workshop, but they still give access to the attendee's VM.

## What's on the VM

Only the setup-specific details. The tools themselves behave as usual.

- **.NET 11 SDK** in `~/.dotnet`. `dotnet` is also linked to `/usr/local/bin` for `sudo`.
- **Node.js** LTS via nvm.
- **Coding agents**, all installed but not signed in:
  - Claude Code (`claude`, in `~/.local/bin`)
  - Codex CLI (`codex`)
  - GitHub Copilot CLI (`copilot`)
  - opencode (`opencode`, in `~/.opencode/bin`)
- **Microsoft Learn CLI** (`mslearn`, also `npx @microsoft/learn-cli`) for current .NET and C# docs.
- **PATH and environment** are set in `/etc/environment`. SSH sessions, VS Code Remote-SSH,
  code-server terminals and every process an agent starts (hooks, Bash tool) find `dotnet`,
  `node` and the CLIs without sourcing `~/.bashrc`. `MSBUILDDISABLENODEREUSE=1` is set, so no
  MSBuild nodes are left running after a build.
- **Sandbox**: `bubblewrap` and `socat` are installed. Ubuntu's AppArmor profile that blocks
  nested user namespaces for bwrap is replaced, so the Claude Code and Codex sandboxes work.
- **Playwright Chromium** with system libraries, matching the Playwright package in the steps.
  On a version mismatch, run the `playwright.ps1` from the built E2E test project:
  `pwsh tests/TripCurrency.E2E.Tests/bin/Debug/net11.0/playwright.ps1 install chromium`.
- **PowerShell** (`pwsh`), **GitHub CLI** (`gh`, not signed in).
- **code-server** (VS Code in the browser) and **Caddy** (Let's Encrypt certificate, HTTPS proxy).
  Both start on boot. code-server has the free C# extension from Open VSX, not Microsoft's C# Dev
  Kit.
- Usual CLI tools: git (default branch `main`, user `Workshop`), vim, nano, jq, ripgrep, `fdfind`
  (Ubuntu's name for fd), tree, htop, tmux, build-essential, Python 3.

## Workshop project and steps

The material comes from the public workshop repository
https://github.com/rstropek/2026-12-09-net-agent (folder `steps/`).

- **`~/workshop`**: the attendee's project. A copy of `steps/step-0` as its own git repo, with one
  commit and the tag `step-0`. This is where the attendee and their agent work all day.
- **`~/steps/step-0` to `~/steps/step-8`**: reference copies of every step, used for catching up.
  They contain the solutions of later steps. Don't copy code from there unless the attendee asks
  to catch up. The workshop is about what the agent does at each step.
- Every step has its own `AGENTS.md`. It is the source of truth for that step's stack and rules.
  Read it before working on the code. From step 5 on, `dotnet run gate.cs -- --fast` is the one
  command that says whether the code is OK.
- `dotnet run doctor.cs` in `~/workshop` checks the environment and ends with `DOCTOR: READY`.

Catch up to a later step (here step 3). This keeps the attendee's git history:

```bash
cd ~/workshop
rsync -a --delete --exclude .git --exclude bin --exclude obj ~/steps/step-3/ ./
git add -A && git commit -qm "catch up to step-3"
```

Start over from step 0: `setup-workshop.sh --reset`. It moves the old `~/workshop` to
`~/workshop.bak-<timestamp>` and creates a new one. Without `--reset` it only refreshes
`~/steps` from the repository.

## The app

```bash
cd ~/workshop
dotnet run --project src/TripCurrency.Api
```

The API listens on `http://localhost:5180` and also serves the Blazor client. From the laptop it
is reachable at `https://<host>:8443` (Caddy proxies to port 5180). A 502 there means nothing
listens on 5180 yet. API examples: `curl -s "localhost:5180/api/convert?from=EUR&to=CHF&amount=10"`.

`src/TripCurrency.Api/appsettings.Development.json` holds a fake API key. It is part of the
sandbox demo in step 7. Don't print it or copy it into code, tests or docs. Tests don't need it,
they run in the `Testing` environment.

## Open ports

Only these inbound ports are reachable from the internet. Everything else (like 5180 directly) is
blocked. Use the HTTPS proxy, a free port, or SSH port forwarding.

| Port | Use |
|---|---|
| 22 | SSH |
| 443 | `https://<host>`: code-server |
| 8443 | `https://<host>:8443`: HTTPS proxy to `localhost:5180` |
| 8080 | Plain HTTP for other experiments, no sudo needed |
| 80 | Plain HTTP, binding needs `sudo` |

Apps on 8080 or 80 must listen on `0.0.0.0` to be reachable, for example
`dotnet run --project src/TripCurrency.Api --urls http://0.0.0.0:8080`.

## Signing in to the agents

The VM has no browser. Each tool prints a URL. The attendee opens it in the laptop's browser,
signs in, and if asked enters a code there or pastes a code back into the terminal. Attendees only
need the agents they have a subscription for.

| Tool | Sign in | Sign out |
|---|---|---|
| Claude Code | `claude auth login` (or just start `claude`). Key `c` copies the URL. Paste the code from the browser at *Paste code here if prompted*. | `claude auth logout` |
| Codex CLI | `codex login --device-auth`, open the URL, enter the code. Device code login must be enabled first in the ChatGPT security settings (in a workspace, by the admin). | `codex logout` |
| GitHub Copilot CLI | `copilot login` (or `/login` inside `copilot`), then enter the code at `https://github.com/login/device`. Answer yes when asked to store the token as plain text, the VM has no keyring. | `/logout` inside `copilot`, then revoke "GitHub Copilot CLI" under GitHub Settings, Applications, Authorized OAuth Apps |
| opencode | `opencode auth login` (or `/connect` inside `opencode`), then pick a provider: GitHub Copilot, Claude Agent (uses the Claude Code login), OpenAI, or one with an API key. | `opencode auth logout` |
| GitHub CLI (optional) | `gh auth login`, GitHub.com, HTTPS, *Login with a web browser* | `gh auth logout` |

Codex alternatives when device code login is not allowed: an API key with
`printenv OPENAI_API_KEY | codex login --with-api-key`, or connect with
`ssh -L 1455:localhost:1455 <user>@<host>` and run `codex login` there, so the browser callback on
the laptop reaches the VM.

Company accounts (Copilot Business or Enterprise and others) may block the CLI by policy, or may
not allow credentials on a VM someone else runs. Then the attendee uses a private account, works
locally, or watches.

Remind attendees to sign out of every tool at the end of the day.

## tmux

tmux is recommended for anything long-running, including the agent itself. When the SSH
connection drops (Wi-Fi, laptop sleep, VPN), every process started in it dies, and the agent
session with it. Inside tmux it keeps running and the attendee just reattaches. Suggest one
session named `agent` (`tmux new -A -s agent` creates it or reattaches), so everyone uses the
same commands. Many attendees don't know tmux. When it comes up, give them only the few commands
they need: create or attach, list (`tmux ls`), detach (`Ctrl-b d`), a second window (`Ctrl-b c`,
switch with `Ctrl-b n`). A Claude Code session lost outside tmux can be resumed with
`claude --continue`, a Codex session with `codex resume`.

## On the VM

- **Don't ask for the host name.** It is in `/opt/workshop/fqdn`, so give real URLs, like
  `https://$(cat /opt/workshop/fqdn):8443`. `<user>` is `whoami`. Nothing on the VM side needs the
  handout.
- **You are a guest in the attendee's session.** You probably run inside their tmux session, and
  whatever listens on port 5180 is most likely their own `dotnet run`. Don't kill tmux sessions or
  processes you didn't start. Run servers you need in the background and stop them when done, or
  ask the attendee to start them in a second tmux window.
- **Don't weaken the harness to get green.** From step 2 on, warnings are errors, and analyzer,
  architecture and test rules live in `Directory.Build.props`, `.editorconfig`,
  `BannedSymbols.txt` and `tests/`. If a rule blocks you, fix the code. That is the point of the
  workshop.
- **Codex sandbox and `dotnet`:** in Codex's default sandbox (workspace-write) MSBuild cannot
  open the local Unix sockets it needs, so `dotnet build`, `dotnet test`, `dotnet format` and
  `dotnet run gate.cs` hang or fail with `SocketException (13): Permission denied`, and Codex asks
  for approval. Approve `dotnet` with "always", or start `codex --sandbox danger-full-access` (the
  VM is throwaway). From step 7 on, the permission profile in `.codex/config.toml` allows the
  sockets. Codex hooks (step 6) need the project trusted and the hook reviewed once with
  `/hooks`. Fallback: `codex --dangerously-bypass-hook-trust`.
- **Troubleshooting:**
  - Setup incomplete right after the VM was created: tooling is ready when `/opt/workshop/READY`
    exists, the log is `/var/log/workshop-setup.log`. The workshop content is set up after that,
    status in `~/.cache/setup-workshop.status` (`ok` when done), log in
    `~/.cache/setup-workshop.log`. Re-run with `setup-workshop.sh`.
  - `https://<host>:8443` returns 502: nothing listens on port 5180.
  - The first Blazor WebAssembly build is slow. Later builds are fast.
  - Service down: `sudo systemctl status caddy` or `sudo systemctl status code-server@<user>`.
  - Sandbox errors with `bwrap`: check `bwrap --ro-bind / / --proc /proc --dev /dev --unshare-net -- true`.
    If that fails, tell the trainer.
  - VM broken beyond repair: the trainer can rebuild it with the same credentials. Local changes
    are lost, so push anything valuable to a git remote first.

## From the laptop

- **Give the attendee the commands. Don't run `ssh` yourself.** Password login needs an
  interactive terminal, which your shell doesn't have.
- **Recommended: VS Code with Remote-SSH.** Install the extension *Remote - SSH*
  (`ms-vscode-remote.remote-ssh`). Then `F1`, *Remote-SSH: Connect to Host...*, enter
  `<user>@<host>`, choose platform *Linux*, enter the password. Open the folder
  `/home/dev/workshop`. Install *C# Dev Kit*, VS Code installs it on the VM and finds the .NET SDK.
- **Terminal:** `ssh <user>@<host>`, then the password, and `yes` to the host fingerprint on first
  connect. `ssh` is built into Windows (PowerShell), macOS and Linux.
- **Password-free logins** (this also lets you run non-interactive `ssh <user>@<host> '<command>'`
  checks): create a key with `ssh-keygen`, then `ssh-copy-id <user>@<host>` on macOS or Linux.
  Windows has no `ssh-copy-id`. Append the public key to `~/.ssh/authorized_keys` on the VM instead.
- **SSH blocked (common in company networks):** open `https://<host>` in the browser. That is
  code-server with a terminal, the password is `<ssh-password>`. Everything else works the same
  from that terminal.
- **Optional:** `ssh -L <port>:localhost:<port> <user>@<host>` to reach a VM port that is not open
  publicly, for example 5180.
