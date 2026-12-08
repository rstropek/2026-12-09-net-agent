#!/usr/bin/env -S dotnet run
// Quality gate: one command for humans, agents, hooks and CI.
//
//   dotnet run gate.cs              all checks, including the browser test
//   dotnet run gate.cs -- --fast    everything except the browser test
//   dotnet run gate.cs -- --hook    Stop hook mode (Claude Code, Codex, Copilot): format, then --fast;
//                                   when red, prints {"decision":"block","reason":...} on stdout
//
// The last line is always "QUALITY GATE: GREEN" or "QUALITY GATE: RED ...".
#:property TargetFramework=net11.0

using System.Diagnostics;
using System.Text;
using System.Text.Json;

bool hook = args.Contains("--hook");
bool fast = hook || args.Contains("--fast");
string root = Directory.GetCurrentDirectory();
if (!File.Exists(Path.Combine(root, "TripCurrency.slnx")))
{
    Console.Error.WriteLine("Run the gate from the solution folder (where TripCurrency.slnx is).");
    return 1;
}

string? gitDir = Run("git", "rev-parse --absolute-git-dir").Output.Trim() is { Length: > 0 } dir && Directory.Exists(dir) ? dir : null;
string? greenFile = gitDir is null ? null : Path.Combine(gitDir, fast ? "gate-green-fast" : "gate-green");

if (hook)
{
    // What a tool can fix deterministically, the tool fixes. No agent round needed.
    _ = Run("dotnet", "format TripCurrency.slnx");

    // Nothing changed since the last green run (the agent only answered a question)? Then let it stop.
    if (Fingerprint() is { } current && greenFile is not null && File.Exists(greenFile) && File.ReadAllText(greenFile) == current)
    {
        return 0;
    }
}

List<(string Name, string Command)> steps =
[
    ("harness", "(built in) no NoWarn or weakened analysis settings in project files"),
    ("format", "dotnet format whitespace TripCurrency.slnx --verify-no-changes"),
    ("build", "dotnet build TripCurrency.slnx --nologo"),
    ("test", fast
        ? "dotnet test --solution TripCurrency.slnx --no-build --filter-not-trait Category=E2E"
        : "dotnet test --solution TripCurrency.slnx --no-build"),
];

StringBuilder log = new();
string? failed = null;
foreach ((string name, string command) in steps)
{
    Stopwatch watch = Stopwatch.StartNew();
    (int exitCode, string output) = name == "harness" ? CheckHarness() : Run("dotnet", command["dotnet ".Length..]);
    string status = exitCode == 0 ? "ok" : "FAILED";
    Console.Error.WriteLine($"gate: {name,-8} {status,-6} {watch.Elapsed.TotalSeconds,5:0.0}s  {command}");
    if (exitCode != 0)
    {
        failed = name;
        _ = log.Append("$ ").AppendLine(command).AppendLine(Shorten(output.Replace(root + Path.DirectorySeparatorChar, "", StringComparison.Ordinal)));
        break;
    }
}

string redRounds = Path.Combine(gitDir ?? Path.GetTempPath(), "gate-hook-red-rounds");
if (failed is null)
{
    File.Delete(redRounds);
    if (greenFile is not null && Fingerprint() is { } green)
    {
        File.WriteAllText(greenFile, green);
    }

    Console.Error.WriteLine("QUALITY GATE: GREEN");
    return 0;
}

string next = failed switch
{
    "harness" => "Remove the suppression from the project file and fix the cause in the code.",
    "format" => "Run 'dotnet format TripCurrency.slnx', then run the gate again.",
    "build" => "Fix the first error below; the message usually names the replacement. Do not suppress it.",
    _ => "Fix the code (not the test) unless the test itself is wrong; explain why if you change a test.",
};
string verdict = $"QUALITY GATE: RED ({failed}). {next}";

if (hook)
{
    // Codex has no built-in limit for blocked stops. After five red rounds, a human has to look.
    int rounds = (File.Exists(redRounds) && int.TryParse(File.ReadAllText(redRounds), out int n) ? n : 0) + 1;
    if (rounds > 5)
    {
        File.Delete(redRounds);
        Console.Error.WriteLine($"{verdict}\nStill red after five rounds. The agent may stop; a human must look at this.");
        return 0;
    }

    File.WriteAllText(redRounds, rounds.ToString(System.Globalization.CultureInfo.InvariantCulture));

    // Claude Code, Codex and Copilot all read this JSON on stdout and send 'reason' back to the agent.
    string reason = $"{verdict}\nRun 'dotnet run gate.cs -- --fast' to check again. Do not change analyzer, test or hook configuration to get green.\n\n{log}";
    using (Stream stdout = Console.OpenStandardOutput())
    using (Utf8JsonWriter json = new(stdout))
    {
        json.WriteStartObject();
        json.WriteString("decision", "block");
        json.WriteString("reason", reason);
        json.WriteEndObject();
    }

    Console.Out.WriteLine();
    return 0;
}

Console.Error.WriteLine(log);
Console.Error.WriteLine(verdict);
return 1;

(int ExitCode, string Output) Run(string file, string arguments)
{
    ProcessStartInfo start = new(file, arguments)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        WorkingDirectory = root,
    };
    start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
    start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
    start.Environment["Logging__LogLevel__Default"] = "Warning";
    try
    {
        using Process process = Process.Start(start)!;
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return (process.ExitCode, stdout.Result + stderr.Result);
    }
    catch (System.ComponentModel.Win32Exception exception)
    {
        return (127, $"{file}: {exception.Message}");
    }
}

// Rules that live in project files cannot be checked by the compiler itself.
(int ExitCode, string Output) CheckHarness()
{
    string[] forbidden = ["<NoWarn", "<WarningsNotAsErrors", "<TreatWarningsAsErrors>false", "<EnforceCodeStyleInBuild>false", "<AnalysisLevel", "<AnalysisMode", "<RunAnalyzers>false", "<NuGetAudit>false"];
    List<string> findings = [];
    foreach (string project in Directory.EnumerateFiles(root, "*.csproj", SearchOption.AllDirectories))
    {
        string text = File.ReadAllText(project);
        findings.AddRange(forbidden.Where(f => text.Contains(f, StringComparison.Ordinal)).Select(f => $"{Path.GetRelativePath(root, project)}: {f}... is not allowed in project files"));
    }

    return (findings.Count == 0 ? 0 : 1, string.Join(Environment.NewLine, findings));
}

// A tree hash of all files git does not ignore, so a commit in between does not hide a change.
string? Fingerprint()
{
    if (gitDir is null)
    {
        return null;
    }

    string index = Path.Combine(gitDir, "gate-index");
    ProcessStartInfo add = new("git", "add --all") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    add.Environment["GIT_INDEX_FILE"] = index;
    using (Process process = Process.Start(add)!)
    {
        process.WaitForExit();
    }

    ProcessStartInfo write = new("git", "write-tree") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
    write.Environment["GIT_INDEX_FILE"] = index;
    using Process tree = Process.Start(write)!;
    string hash = tree.StandardOutput.ReadToEnd().Trim();
    tree.WaitForExit();
    return tree.ExitCode == 0 && hash.Length > 0 ? hash : null;
}

// Compiler errors: each distinct error line once. Test failures: the messages without stack traces.
static string Shorten(string output)
{
    string[] lines = [.. output.Split('\n').Select(static l => l.TrimEnd('\r')).Where(static l => l.Length > 0)];
    string[] errors = [.. lines.Where(static l => l.Contains(": error ", StringComparison.Ordinal)).Distinct()];
    string[] relevant = errors.Length > 0 ? errors : [.. FailedTests(lines)];
    if (relevant.Length == 0)
    {
        relevant = lines;
    }

    IEnumerable<string> shown = relevant.Length <= 60
        ? relevant
        : relevant[..50].Concat([$"... {relevant.Length - 55} lines left out ..."]).Concat(relevant[^5..]);
    return string.Join(Environment.NewLine, shown);
}

// For each failed test: its name and message, without stack traces and log noise.
static IEnumerable<string> FailedTests(string[] lines)
{
    for (int i = 0; i < lines.Length; i++)
    {
        if (!lines[i].StartsWith("failed ", StringComparison.Ordinal))
        {
            continue;
        }

        yield return lines[i];
        for (int j = i + 1, shown = 0; j < lines.Length && shown < 12 && lines[j].StartsWith(' ', StringComparison.Ordinal); j++)
        {
            string line = lines[j].Trim();
            if (!line.StartsWith("at ", StringComparison.Ordinal) && !line.StartsWith("from ", StringComparison.Ordinal))
            {
                yield return "  " + line;
                shown++;
            }
        }
    }
}
