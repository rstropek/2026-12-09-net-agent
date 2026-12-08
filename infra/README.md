# Workshop VMs

Creates one Ubuntu 24.04 VM per participant (+1 trainer VM `vm-bcnet-00`) in `rg-bcnet-workshop`
for the .NET 11 coding-agent workshop. The concept (why VMs, what changed compared to the earlier
Claude Code workshop) is in [`concept.md`](../concept.md), section 8.

| File | Purpose |
|---|---|
| `config.sh` | Defaults (RG `rg-bcnet-workshop`, region `swedencentral`, `Standard_D4s_v5`, user `dev`, 4 participants, workshop repo/branch). Each can be overridden via env var. |
| `main.bicep` | VNet + NSG (ports 22, 80, 443, 8443, 8080) + N VMs via AVM `avm/res/compute/virtual-machine`, each with a public IP + DNS name. |
| `cloud-init.yaml` | Installs the tooling (see below) and writes `/usr/local/bin/setup-workshop.sh`, which sets up the workshop content from the repo. |
| `deploy.sh` | Quota check, create RG, generate passwords, roll out the deployment stack (with retry), write credentials + German handout. |
| `verify.sh` | Checks per VM (OK / WARN / FAIL): cloud-init finished, global env, tool versions, bubblewrap sandbox, services, `~/workshop` builds + `doctor.cs` READY, `~/steps`, Playwright, `steps/step-8` `gate.cs` GREEN (incl. browser test), ports, HTTPS certificate. Takes ~1 min per VM (VMs run in parallel). |
| `destroy.sh` | Deletes all resources in the RG (the RG itself is kept, empty). |

## Workflow

```bash
az login                      # pick the right subscription: az account set -s <id>
cd infra
./deploy.sh                   # 4 participants -> 5 VMs; -n <count> for a different number, -y to skip the prompt
./verify.sh                   # waits until cloud-init has finished (~10-15 min after deployment)
./verify.sh vm-bcnet-00       # only one VM
```

Files in `infra/credentials/` (git-ignored, `chmod 600`):

- `credentials-<ts>.md` / `.csv`: SSH user/password and host per VM, plus the German handout
  (how to connect with VS Code Remote-SSH / SSH / browser, how each agent signs in over SSH)
- `params-<ts>.json`: all deployment parameters incl. passwords (for repairs and growing, see below)

VMs where Azure botches OS provisioning (`OSProvisioningInternalError`) are deleted automatically by
`deploy.sh` and recreated with the same secrets (max. 2 retries).

### Test VM first, then grow

```bash
./deploy.sh -n 0 -y                                   # trainer VM only
./verify.sh                                           # repo-dependent checks are WARN until the steps are pushed
# ...push steps/, then on the VM as dev: setup-workshop.sh
./deploy.sh -r credentials/params-<ts>.json -n 4 -y   # keeps vm-bcnet-00 and its password, adds 01..04
```

Growing only works if `cloud-init.yaml` (and the repo URL/ref) did not change since VM 00 was deployed,
because Azure cannot change `customData` of an existing VM. Otherwise delete VM 00 first
(`az vm delete -g rg-bcnet-workshop -n vm-bcnet-00 --yes`); it is recreated with the same hostname and password.

### Rebuild a single VM (e.g. a participant broke it)

```bash
az vm delete -g rg-bcnet-workshop -n vm-bcnet-03 --yes
./deploy.sh -r credentials/params-<ts>.json -y      # same credentials as before
```

## On every VM

- **Workshop content** (`/usr/local/bin/setup-workshop.sh`, run by cloud-init as `dev`; idempotent, re-run it over SSH
  as `dev` after pushing new steps). It clones `STARTER_REPO` (`config.sh`, default
  `https://github.com/rstropek/2026-12-09-net-agent`, branch `main`; must be public) and then:
  - copies `steps/` to `~/steps` (refreshed on every run, for catching up),
  - copies `steps/step-0` to `~/workshop` as its own git repo with one commit and tag `step-0` (only if `~/workshop`
    does not exist yet; `setup-workshop.sh --reset` moves an existing one to `~/workshop.bak-<ts>` and recreates it),
  - builds `~/steps/step-8` (fills the NuGet cache) and `~/workshop`,
  - installs Playwright Chromium incl. system libraries through the built e2e project's `playwright.ps1` (`pwsh`),
    because the browser revision must match the NuGet package.

  If `steps/` (or the Playwright project) is not on GitHub yet, it prints a note and skips that part.
  Result: `~/.cache/setup-workshop.status`, log: `~/.cache/setup-workshop.log`.
- **.NET 11 SDK** via `dotnet-install.sh --channel 11.0` into `~/.dotnet` (global tools and workloads without sudo),
  symlinked as `/usr/local/bin/dotnet`.
- **Agents:** Claude Code (native installer, `~/.local/bin`), Codex CLI (`npm i -g @openai/codex`),
  GitHub Copilot CLI (`npm i -g @github/copilot`), opencode (install script from opencode.ai, `~/.opencode/bin`),
  Microsoft Learn CLI (`npm i -g @microsoft/learn-cli`, command `mslearn`). All without auth; attendees sign in
  with their own accounts (see the handout).
- Node.js LTS via nvm, GitHub CLI (`gh`), PowerShell (`pwsh`, Microsoft apt repo), build-essential, git, jq,
  ripgrep, tmux, python3, …
- **Global environment** in `/etc/environment` (PAM: SSH sessions incl. non-interactive ones, VS Code Remote-SSH;
  also loaded by code-server via a systemd drop-in): `PATH` with `~/.dotnet`, `~/.dotnet/tools`, `~/.local/bin`,
  `~/.opencode/bin` and the nvm Node, `DOTNET_ROOT`, `MSBUILDDISABLENODEREUSE=1`, `DOTNET_CLI_TELEMETRY_OPTOUT=1`,
  `DOTNET_NOLOGO=1`. So agents, hooks and `ssh host dotnet ...` find everything without `~/.bashrc`.
- **Sandbox:** bubblewrap + socat, and the AppArmor fix from the September storybook: an unconfined `bwrap` profile
  with `userns` replaces Ubuntu's `bwrap-userns-restrict` (otherwise every command in the Claude Code sandbox fails
  with `apply-seccomp: write /proc/self/setgroups … Permission denied`).
- **code-server** (VS Code in the browser incl. terminal) at `https://<host>`, as a fallback in case SSH is blocked
  by corporate networks. Password = SSH password. Microsoft's C# / C# Dev Kit extensions are not on Open VSX,
  so the community fork `muhammad-sammy.csharp` is installed. Recommended editor: local VS Code with Remote-SSH.
- **App:** Caddy publishes the API on `localhost:5180` (launch profile) at `https://<host>:8443`. Caddy obtains a
  Let's Encrypt certificate for 443/8443 via TLS-ALPN on 443, so port 80 stays free. 80 (root only) and 8080 are open
  for experiments.
- Unattended upgrades and the apt timers are disabled (no dpkg lock or service restarts during the workshop).
- Setup log: `/var/log/workshop-setup.log`; marker `/opt/workshop/READY` once the tooling is ready;
  boot diagnostics/serial console enabled in the portal.

## Notes

- **Secrets in customData:** the code-server password (= SSH password) is passed via cloud-init `customData` and is
  therefore visible to anyone who can read the RG's deployment history. Acceptable for the training scenario.
- **Let's Encrypt:** Hostnames are stable per RG (`bcnet-NN-<hash>`). LE allows max. 5 certificates per identical
  hostname per week. So don't redeploy a VM more than ~4× per week, otherwise the certificate is missing
  (code-server is then only reachable via SSH tunnel).
- **Sign-ins:** attendees' agent and GitHub credentials end up on VMs run by the trainer. The handout says so and asks
  them to sign out at the end; run `destroy.sh` right after the workshop.

After the workshop:

```bash
./destroy.sh
```
