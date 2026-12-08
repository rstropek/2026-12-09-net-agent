using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace TripCurrency.Analyzers;

/// <summary>
/// TRIP001: every suppression of a diagnostic needs a written reason.
/// <c>#pragma warning disable</c> needs a comment on the same line,
/// <c>[SuppressMessage]</c> needs a non-empty <c>Justification</c>.
/// No configuration switch does this, so it is a custom analyzer.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SuppressionJustificationAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "TRIP001";

    public static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "Suppressions need a justification",
        messageFormat: "{0} without a justification. Fix the cause instead. If a suppression is really needed, {1}, and expect a human review.",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A suppressed diagnostic hides a rule. The reason must be written down so a reviewer can judge it.");

    private static readonly ImmutableHashSet<string> SuppressionAttributes =
        ["SuppressMessage", "SuppressMessageAttribute", "UnconditionalSuppressMessage", "UnconditionalSuppressMessageAttribute"];

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzePragmas);
        context.RegisterSyntaxNodeAction(AnalyzeAttribute, SyntaxKind.Attribute);
    }

    private static void AnalyzePragmas(SyntaxTreeAnalysisContext context)
    {
        SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);
        foreach (SyntaxTrivia trivia in root.DescendantTrivia(descendIntoTrivia: true))
        {
            if (trivia.GetStructure() is PragmaWarningDirectiveTriviaSyntax pragma
                && pragma.DisableOrRestoreKeyword.IsKind(SyntaxKind.DisableKeyword)
                && !HasComment(pragma))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule, pragma.GetLocation(), "'#pragma warning disable'", "add the reason as a comment on the same line"));
            }
        }
    }

    private static bool HasComment(PragmaWarningDirectiveTriviaSyntax pragma)
    {
        // The trailing comment is trivia of the directive's last token before the end of the line.
        return pragma.DescendantTrivia()
            .Any(static t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) && t.ToString().TrimStart('/').Trim().Length > 0);
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context)
    {
        AttributeSyntax attribute = (AttributeSyntax)context.Node;
        string name = attribute.Name switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => "",
        };

        if (!SuppressionAttributes.Contains(name))
        {
            return;
        }

        AttributeArgumentSyntax? justification = attribute.ArgumentList?.Arguments
            .FirstOrDefault(static a => a.NameEquals?.Name.Identifier.ValueText == "Justification");

        bool hasText = justification?.Expression is LiteralExpressionSyntax literal
            && literal.Token.ValueText.Trim().Length > 0;
        bool isNonLiteral = justification is not null && justification.Expression is not LiteralExpressionSyntax;

        if (!hasText && !isNonLiteral)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule, attribute.GetLocation(), $"[{name}]", "set Justification = \"...\""));
        }
    }
}
