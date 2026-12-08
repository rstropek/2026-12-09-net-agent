#!/usr/bin/env -S dotnet run
// Checks that this machine is ready for the workshop: dotnet run doctor.cs
#:property TargetFramework=net11.0

using System.Diagnostics;

int missing = 0;

Check("required", ".NET 11 SDK", "dotnet", "--list-sdks", static o => o.Split('\n').Any(static l => l.StartsWith("11.", StringComparison.Ordinal)), "https://dotnet.microsoft.com/download/dotnet/11.0");
Check("required", "git", "git", "--version", null, "https://git-scm.com/downloads");

string[] agents = [.. new[]
{
    Probe("Claude Code", "claude", "--version"),
    Probe("Codex CLI", "codex", "--version"),
    Probe("GitHub Copilot CLI", "copilot", "--version"),
    Probe("opencode", "opencode", "--version"),
}.Where(static a => a is not null).Select(static a => a!)];
Report(agents.Length > 0 ? "ok" : "MISSING", "required", "a coding agent",
    agents.Length > 0 ? string.Join(", ", agents) : "install one: Claude Code, Codex CLI, Copilot CLI or opencode (or use Copilot in VS / VS Code)");

Check("optional", "Node.js 22+ (Microsoft Learn CLI)", "node", "--version",
    static o => int.TryParse(o.TrimStart('v').Split('.')[0], out int major) && major >= 22, "https://nodejs.org");

if (OperatingSystem.IsLinux())
{
    Check("optional", "bubblewrap (sandbox, step 7)", "bwrap", "--version", null, "sudo apt install bubblewrap");
    Check("optional", "socat (sandbox, step 7)", "socat", "-V", null, "sudo apt install socat");
}

string browsers = OperatingSystem.IsWindows()
    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ms-playwright")
    : OperatingSystem.IsMacOS()
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Caches", "ms-playwright")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache", "ms-playwright");
bool chromium = Directory.Exists(browsers) && Directory.EnumerateDirectories(browsers, "chromium*").Any();
Report(chromium ? "ok" : "MISSING", "optional", "Playwright Chromium (e2e test, step 4)",
    chromium ? browsers : "only needed to run the browser test yourself; see steps/README.md");

Console.WriteLine();
Console.WriteLine(missing == 0 ? "DOCTOR: READY" : $"DOCTOR: {missing} required item(s) missing");
return missing == 0 ? 0 : 1;

void Check(string level, string name, string file, string arguments, Func<string, bool>? accept, string hint)
{
    (int exitCode, string output) = Run(file, arguments);
    bool ok = exitCode == 0 && (accept?.Invoke(output) ?? true);
    string detail = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .FirstOrDefault(line => accept?.Invoke(line) ?? true) ?? FirstLine(output);
    Report(ok ? "ok" : "MISSING", level, name, ok ? detail : hint);
}

void Report(string status, string level, string name, string detail)
{
    if (status != "ok" && level == "required")
    {
        missing++;
    }

    Console.WriteLine($"{status,-8} {level,-9} {name,-40} {detail}");
}

static string? Probe(string name, string file, string arguments)
{
    (int exitCode, string output) = Run(file, arguments);
    return exitCode == 0 ? $"{name} {FirstLine(output)}" : null;
}

static string FirstLine(string text)
{
    return text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault() ?? "";
}

static (int ExitCode, string Output) Run(string file, string arguments)
{
    try
    {
        ProcessStartInfo start = new(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        using Process process = Process.Start(start)!;
        process.StandardInput.Close();
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(TimeSpan.FromSeconds(20)))
        {
            process.Kill(entireProcessTree: true);
            return (-1, "timed out");
        }

        return (process.ExitCode, stdout.Result + stderr.Result);
    }
    catch (System.ComponentModel.Win32Exception)
    {
        return (-1, "");
    }
}
