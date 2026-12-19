using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DTS.DDD.Analyzers.Analyzers;

/// <summary>
/// DDD00129: the argument of <c>[RateLimited]</c> is a constant of a class marked <c>[RateLimits]</c>, so the
/// catalogue has the limit that the request names.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RateLimitedAnalyzer : DiagnosticAnalyzer
{
    private const string RateLimited = "DTS.DDD.RateLimiting.RateLimitedAttribute";
    private const string Catalogue = "DTS.DDD.RateLimiting.RateLimitsAttribute";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.RateLimitNotInCatalogue];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            if (start.Compilation.GetTypeByMetadataName(RateLimited) is not { } rateLimited
                || start.Compilation.GetTypeByMetadataName(Catalogue) is not { } catalogue)
            {
                return;
            }

            start.RegisterSyntaxNodeAction(node => Analyze(node, rateLimited, catalogue), SyntaxKind.Attribute);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, INamedTypeSymbol rateLimited, INamedTypeSymbol catalogue)
    {
        var attribute = (AttributeSyntax)context.Node;
        if (context.SemanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor
            || !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, rateLimited)
            || attribute.ArgumentList?.Arguments.FirstOrDefault() is not { } argument)
        {
            return;
        }

        var named = context.SemanticModel.GetSymbolInfo(argument.Expression, context.CancellationToken).Symbol;
        if (named is IFieldSymbol { IsConst: true } field
            && field.ContainingType.GetAttributes().Any(each => SymbolEqualityComparer.Default.Equals(each.AttributeClass, catalogue)))
        {
            return;
        }

        var request = attribute.FirstAncestorOrSelf<TypeDeclarationSyntax>()?.Identifier.Text ?? "a request";
        var what = named is IFieldSymbol other ? $"'{other.ContainingType.Name}.{other.Name}', which no [RateLimits] class declares" : $"'{argument.Expression}', which is no constant of a [RateLimits] class";
        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.RateLimitNotInCatalogue, argument.GetLocation(), request, what));
    }
}
