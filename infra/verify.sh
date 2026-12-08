#!/usr/bin/env bash
# Checks every VM in $RESOURCE_GROUP (or only the VMs given as arguments):
# cloud-init finished, global environment, tool versions (dotnet 11, node, git, gh, claude, codex,
# copilot, opencode, mslearn, pwsh, code-server), bubblewrap sandbox, services, workshop content
# (~/workshop builds, doctor.cs READY, ~/steps, Playwright Chromium, step-8 gate.cs GREEN), ports, HTTPS certificate.
# Waits for cloud-init to finish if it is still running.
# Each line is OK, WARN (e.g. workshop content not pushed yet) or FAIL.
#
#   ./verify.sh                  # all VMs
#   ./verify.sh vm-bcnet-00      # only this VM
set -euo pipefail
cd "$(dirname "$0")"
source ./config.sh

if (($# > 0)); then
  VMS="$*"
else
  VMS=$(az vm list -g "$RESOURCE_GROUP" --query "[].name" -o tsv | sort)
fi
[[ -z "$VMS" ]] && { echo "No VMs in $RESOURCE_GROUP"; exit 1; }

# Executed as root via run-command. The user-level checks go into a temp script
# that runs as the admin user (avoids sudo -i quoting issues).
read -r -d '' REMOTE <<'EOF' || true
U="__ADMIN_USER__"
cloud-init status --wait >/dev/null 2>&1 || true
echo "cloud-init: $(cloud-init status | tail -1)"
if [ -f /opt/workshop/READY ]; then echo "OK   READY marker"; else echo "FAIL READY marker missing (see /var/log/workshop-setup.log)"; fi
cat >/tmp/ws-check.sh <<'INNER'
cd "$HOME"
# Only what PAM gives every SSH session (also non-login, non-interactive shells): /etc/environment
set -a; . /etc/environment; set +a
ok()   { echo "OK   $*"; }
warn() { echo "WARN $*"; }
bad()  { echo "FAIL $*"; }
chk() { # label command...
  local label="$1" out; shift
  if out=$("$@" 2>&1); then ok "$label: $(head -1 <<<"$out")"; else bad "$label: $(head -1 <<<"$out")"; fi
}
[ "$DOTNET_ROOT" = "$HOME/.dotnet" ] && ok "DOTNET_ROOT=$DOTNET_ROOT" || bad "DOTNET_ROOT not set globally"
[ "$MSBUILDDISABLENODEREUSE" = 1 ] && [ "$DOTNET_CLI_TELEMETRY_OPTOUT" = 1 ] \
  && ok "MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_TELEMETRY_OPTOUT=1" || bad "MSBUILDDISABLENODEREUSE/DOTNET_CLI_TELEMETRY_OPTOUT not set globally"
SDKS=$(dotnet --list-sdks 2>&1 | awk '{print $1}' | tr '\n' ' ')
grep -q '^11\.0\.' <<<"$SDKS" && ok "dotnet SDKs: $SDKS" || bad "dotnet SDK 11.0 missing: $SDKS"
chk "node"        node -v
chk "npm"         npm -v
chk "git"         git --version
chk "gh"          gh --version
chk "claude"      claude --version
chk "codex"       codex --version
chk "copilot"     copilot --version
chk "opencode"    opencode --version
chk "mslearn"     mslearn --version
chk "pwsh"        pwsh -NoProfile -Command '$PSVersionTable.PSVersion.ToString()'
chk "code-server" code-server --version
chk "jq/rg/tmux"  bash -c 'jq --version && rg --version | head -1 && tmux -V'
chk "socat"       bash -c 'socat -V | grep -m1 "socat version"'
code-server --list-extensions 2>/dev/null | grep -qi csharp && ok "code-server C# extension: $(code-server --list-extensions | grep -i csharp | tr '\n' ' ')" \
  || warn "code-server C# extension missing"
chk "bubblewrap (bwrap --ro-bind / / --unshare-net -- true)" bwrap --ro-bind / / --unshare-net -- true
chk "bubblewrap with /proc and /dev" bwrap --ro-bind / / --proc /proc --dev /dev --unshare-net -- true
echo "setup-workshop.sh status: $(cat "$HOME/.cache/setup-workshop.status" 2>/dev/null || echo 'not run')"
if [ -d "$HOME/steps" ]; then ok "~/steps: $(ls "$HOME/steps" | tr '\n' ' ')"; else warn "~/steps missing (steps not pushed yet? then run setup-workshop.sh)"; fi
if [ -d "$HOME/workshop" ]; then
  cd "$HOME/workshop"
  git rev-parse -q --verify refs/tags/step-0 >/dev/null && ok "~/workshop: git repo, tag step-0, $(git rev-list --count HEAD) commit(s)" \
    || bad "~/workshop: no git tag step-0"
  T=$(find . -maxdepth 1 \( -name '*.slnx' -o -name '*.sln' \) | sort | head -1)
  if out=$(dotnet build ${T:+"$T"} -nologo -v q 2>&1); then ok "~/workshop builds"; else bad "~/workshop build failed: $(grep -m3 -E 'error|Error' <<<"$out" | tr '\n' ' ')"; fi
  if [ -f doctor.cs ]; then
    out=$(timeout 300 dotnet run doctor.cs 2>&1 | tail -1)
    [ "$out" = "DOCTOR: READY" ] && ok "~/workshop doctor.cs: $out" || bad "~/workshop doctor.cs: $out"
  fi
  cd "$HOME"
else
  warn "~/workshop missing (steps not pushed yet? then run setup-workshop.sh)"
fi
PW=$(ls -d "$HOME"/.cache/ms-playwright/chromium-* 2>/dev/null | xargs -r -n1 basename | tr '\n' ' ')
[ -n "$PW" ] && ok "playwright: $PW" || warn "playwright chromium not installed (needs the e2e project in steps/step-8)"
# Full gate of the final step (format, build, all tests incl. the Playwright browser test)
if [ -f "$HOME/steps/step-8/gate.cs" ]; then
  out=$(cd "$HOME/steps/step-8" && timeout 600 dotnet run gate.cs 2>&1 | tail -1)
  [ "$out" = "QUALITY GATE: GREEN" ] && ok "~/steps/step-8 gate.cs: $out" || bad "~/steps/step-8 gate.cs: $out"
else
  warn "~/steps/step-8/gate.cs missing, gate not run"
fi
INNER
chmod 755 /tmp/ws-check.sh
cd /tmp && sudo -u "$U" -H bash /tmp/ws-check.sh
rm -f /tmp/ws-check.sh
for s in "code-server@$U" caddy; do
  [ "$(systemctl is-active "$s")" = active ] && echo "OK   service $s" || echo "FAIL service $s: $(systemctl is-active "$s")"
done
ss -ltn 'sport = :80' | tail -n +2 | grep -q . && echo "WARN port 80 in use" || echo "OK   port 80 free"
sudo -u "$U" sudo -n true 2>/dev/null && echo "OK   passwordless sudo for $U" || echo "WARN no passwordless sudo for $U"
EOF
REMOTE="${REMOTE//__ADMIN_USER__/$ADMIN_USER}"

OUT=$(mktemp -d)
trap 'rm -rf "$OUT"' EXIT
for vm in $VMS; do
  (
    fqdn=$(az network public-ip show -g "$RESOURCE_GROUP" -n "$vm-pip" --query dnsSettings.fqdn -o tsv 2>/dev/null || true)
    {
      echo "=== $vm ($fqdn)"
      az vm run-command invoke -g "$RESOURCE_GROUP" -n "$vm" --command-id RunShellScript \
        --scripts "$REMOTE" --query "value[0].message" -o tsv 2>&1 \
        | sed -e '/^Enable succeeded/d' -e '/^\[stdout\]/d' -e '/^\[stderr\]/d' -e '/^$/d' -e 's/^/  /'
      if timeout 5 bash -c "</dev/tcp/$fqdn/22" 2>/dev/null; then echo "  OK   port 22 reachable"; else echo "  FAIL port 22 NOT reachable"; fi
      # code-server via Caddy with a publicly trusted certificate (no -k!)
      code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 15 "https://$fqdn/healthz" || true)
      [[ "$code" == 200 ]] && echo "  OK   code-server https://$fqdn (200)" || echo "  FAIL code-server https://$fqdn ($code; 000 = TLS/connection failed)"
      code=$(curl -s -o /dev/null -w '%{http_code}' --max-time 15 "https://$fqdn:8443/" || true)
      case "$code" in
        000) echo "  FAIL app https://$fqdn:8443 (TLS/connection failed)" ;;
        502) echo "  OK   app https://$fqdn:8443 (502: certificate ok, no app on localhost:5180 yet)" ;;
        *)   echo "  OK   app https://$fqdn:8443 ($code)" ;;
      esac
    } >"$OUT/$vm.txt"
  ) &
done
wait
cat "$OUT"/*.txt

echo
BAD=$(grep -l -E "^  (FAIL|cloud-init: status: (error|running))" "$OUT"/*.txt | xargs -r -n1 basename | sed 's/\.txt$//' || true)
WARNS=$(cat "$OUT"/*.txt | grep -c "^  WARN" || true)
if [[ -n "$BAD" ]]; then
  echo "FAIL on: $BAD"; exit 1
fi
echo "All $(wc -w <<<"$VMS") VMs ready ($WARNS warning(s))."
