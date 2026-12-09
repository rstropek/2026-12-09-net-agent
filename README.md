# Loop Engineering für .NET: von Prosa zu Code

Material zum **Hands-on-Workshop "KI mit Claude Code, OpenAI Codex und GitHub Copilot"**,
betterCode() .NET 11.0, online, 9. Dezember 2026.

> Ein Coding Agent ist ein stochastischer Problemlöser. Zum Produktivitäts-Turbo wird er,
> sobald deterministische Werkzeuge seine Arbeit prüfen.
>
> **Eine Coding-Guideline, die sich per Code prüfen lässt, aber in AGENTS.md steht, ist ein Bug.**

Wir starten mit einer schwachen App (TripCurrency, ein Währungsrechner für die Reise) und
einer AGENTS.md mit 14 Regeln. Schritt für Schritt wandert jede Regel in Code: Typen,
Analyzer, Architekturtests, Tests, ein Quality Gate, ein Stop-Hook, Sandbox, CI. Am Ende ist
AGENTS.md eine Landkarte statt eines Regelwerks.

## Variante 1: Workshop-VM (empfohlen)

Du bekommst über die Veranstalter einen persönlichen Zugang zu einer vorbereiteten Ubuntu-VM.
Dort sind .NET 11, Node.js, Claude Code, Codex, GitHub Copilot CLI, opencode und Playwright
installiert.

- Verbinden: VS Code mit der Erweiterung **Remote - SSH** (empfohlen), ein SSH-Client, oder im
  Browser über `https://<deine-vm>` (code-server)
- Arbeitsordner: `~/workshop` (Stand `step-0`, eigenes git-Repository)
- Alle Zwischenstände: `~/steps/step-0` bis `~/steps/step-8`
- Melde dich mit deinem eigenen Konto bei mindestens einem Agent an. Die Befehle stehen in
  deinem Handout.
- Bitte am Ende abmelden. Die VMs werden direkt nach dem Workshop gelöscht.

```bash
cd ~/workshop
dotnet run doctor.cs     # muss mit "DOCTOR: READY" enden
```

Codex auf der VM: Die Standard-Sandbox von Codex blockiert die lokalen Sockets, die MSBuild
braucht. Erlaube `dotnet`-Befehle mit "always", oder starte auf der VM `codex --sandbox danger-full-access`
(die VM ist eine Wegwerf-Umgebung). Ab Schritt 7 regelt das ein Profil in `.codex/config.toml`.

Hinweis: Firmenkonten für GitHub Copilot oder andere Agents landen damit auf einer VM, die der
Trainer betreibt. Prüfe, ob deine Firma das erlaubt. Sonst arbeite lokal oder schau zu.

## Variante 2: lokal

Voraussetzungen:

- .NET 11 SDK, git, Visual Studio oder VS Code
- Mindestens ein Coding Agent mit Anmeldung: Claude Code, Codex, GitHub Copilot (CLI oder
  Agent Mode in VS / VS Code) oder opencode
- Optional: Node.js 22+ für `npx @microsoft/learn-cli`, Playwright-Browser für den E2E-Test,
  Linux, macOS oder WSL für die Sandbox in Schritt 7

```bash
git clone https://github.com/rstropek/2026-12-09-net-agent.git
cp -r 2026-12-09-net-agent/steps/step-0 ~/tripcurrency     # außerhalb des Repos!
cd ~/tripcurrency
git init -q && git add -A && git commit -qm "step-0" && git tag step-0
dotnet run doctor.cs
```

Warum außerhalb? Ein Agent, der im Repository startet, liest auch die Lösungen der späteren
Schritte.

Windows: Die Skills liegen in `.agents/skills`. Claude Code findet sie über einen Symlink in
`.claude/skills`. Wenn git unter Windows keine Symlinks anlegt, kopiere den Ordner
`.agents/skills/qa` nach `.claude/skills/qa`.

## Aufholen

Wenn du hinterherhängst, übernimm einfach den nächsten Stand:

```bash
cd ~/workshop
rsync -a --delete --exclude .git --exclude bin --exclude obj ~/steps/step-3/ ./
git add -A && git commit -qm "catch up to step-3"
```

Mehr dazu in [steps/README.md](steps/README.md).

Alle Prompts und Befehle zum Kopieren stehen in [storybook.md](storybook.md).

## Inhalt des Repositories

| Pfad | Inhalt |
|---|---|
| [`steps/`](steps/) | Die Zwischenstände `step-0` bis `step-8` |
| [`storybook.md`](storybook.md) | Ablauf des Tages (Trainer-Checkliste, Englisch) |
| [`concept.md`](concept.md) | Konzept und Entscheidungen hinter dem Workshop |
| [`infra/`](infra/) | Azure-VMs für die Teilnehmenden |

## Checkliste für die Baseline-Aufgabe

Wir lösen dieselbe Aufgabe am Anfang (zweimal) und am Ende. Notiere für jeden Lauf:

| Prüfpunkt | Lauf 1 | Lauf 2 | Finale |
|---|---|---|---|
| Durchgehend `decimal`, explizites `MidpointRounding`? | | | |
| Unbekannte Währung / fehlende Stückelung behandelt? | | | |
| Fehler als `application/problem+json`? | | | |
| Logik außerhalb des Endpoints? | | | |
| Kein neues `DateTime.Now`, keine kulturabhängige Formatierung? | | | |
| Rundung mit einem Test abgedeckt, der eine falsche Mittelwert-Rundung finden würde? | | | |
| Hat der Agent Format, Build und Tests laufen lassen, bevor er aufgehört hat? | | | |
