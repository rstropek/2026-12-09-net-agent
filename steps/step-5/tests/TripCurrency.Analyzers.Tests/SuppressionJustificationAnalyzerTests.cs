using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TripCurrency.Analyzers.Tests;

public class SuppressionJustificationAnalyzerTests
{
    [Theory]
    [InlineData("#pragma warning disable CA1822")]
    [InlineData("#pragma warning disable CA1822 //")]
    [InlineData("#pragma warning disable")]
    public async Task PragmaWithoutCommentIsReported(string pragma)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync($$"""
            {{pragma}}
            class C { }
            """);

        Diagnostic diagnostic = Assert.Single(diagnostics);
        Assert.Equal("TRIP001", diagnostic.Id);
        Assert.Contains("comment on the same line", diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
    }

    [Fact]
    public async Task PragmaWithCommentIsAllowed()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
            #pragma warning disable CA1822 // Public API shape is fixed by the JSON contract.
            class C { }
            #pragma warning restore CA1822
            """);

        Assert.Empty(diagnostics);
    }

    [Theory]
    [InlineData("""[SuppressMessage("Design", "CA1000")]""")]
    [InlineData("""[SuppressMessage("Design", "CA1000", Justification = "")]""")]
    [InlineData("""[SuppressMessage("Design", "CA1000", Justification = "  ")]""")]
    [InlineData("""[System.Diagnostics.CodeAnalysis.SuppressMessageAttribute("Design", "CA1000")]""")]
    [InlineData("""[UnconditionalSuppressMessage("Trimming", "IL2026")]""")]
    public async Task SuppressMessageWithoutJustificationIsReported(string attribute)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync($$"""
            using System.Diagnostics.CodeAnalysis;
            {{attribute}}
            class C { }
            """);

        Assert.Equal("TRIP001", Assert.Single(diagnostics).Id);
    }

    [Fact]
    public async Task SuppressMessageWithJustificationIsAllowed()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
            using System.Diagnostics.CodeAnalysis;
            [SuppressMessage("Design", "CA1000", Justification = "Factory methods read better here.")]
            class C { }
            """);

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task OtherAttributesAreIgnored()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("""
            [System.Obsolete]
            class C { }
            """);

        Assert.Empty(diagnostics);
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        // Compile against the assemblies of the running test host; no reference packages to download.
        string[] platform = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator);
        CSharpCompilation compilation = CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            platform.Where(static path => path.EndsWith(".dll", StringComparison.Ordinal)).Select(static path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return await compilation
            .WithAnalyzers([new SuppressionJustificationAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }
}
