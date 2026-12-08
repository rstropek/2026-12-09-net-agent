---
name: qa
description: Run the TripCurrency quality gate (format, build with analyzers, all tests) and fix what it reports. Use before you say a task is done, after larger changes, or when the user asks for QA.
---

# QA

1. Run `dotnet run gate.cs -- --fast` in the solution folder. Use `dotnet run gate.cs` (without `--fast`) before a commit; it also runs the browser test.
2. The last line is `QUALITY GATE: GREEN` or `QUALITY GATE: RED (<step>). <what to do>`.
3. If red, fix the first problem in the output and run the gate again. The message of an analyzer error usually names the replacement API.
4. Never make the gate green by changing its rules: no `NoWarn`, `#pragma warning disable`, `[SuppressMessage]`, lowered severities in `.editorconfig`, edits to `Directory.Build.props`, `BannedSymbols.txt`, `gate.cs`, hook settings, or weakened tests. If you think a rule is wrong, stop and say so.
5. Report the last line of the gate output in your answer.
