using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DTS.DDD.HotChocolate.Analyzers;

/// <summary>
/// DDD00123, off by default: <c>[ExtendObjectType]</c> with the name <c>Query</c>, <c>Mutation</c> or
/// <c>Subscription</c>, as <c>[ExtendObjectType(OperationTypeNames.Query)]</c> writes it.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OperationTypeExtensionAnalyzer : DiagnosticAnalyzer
{
    private static readonly ImmutableArray<string> OperationTypes = ["Query", "Mutation", "Subscription"];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.OperationTypeExtended];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            var attribute = start.Compilation.GetTypeByMetadataName(KnownTypes.ExtendObjectTypeAttribute);
            if (attribute is null)
            {
                return;
            }

            start.RegisterSymbolAction(symbol => Analyze(symbol, attribute), SymbolKind.NamedType);
        });
    }

    private static void Analyze(SymbolAnalysisContext context, INamedTypeSymbol extend)
    {
        foreach (var attribute in context.Symbol.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, extend)
                || attribute.ConstructorArguments.FirstOrDefault().Value is not string name
                || !OperationTypes.Contains(name))
            {
                continue;
            }

            var location = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation()
                           ?? context.Symbol.Locations.FirstOrDefault();
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.OperationTypeExtended, location, name, context.Symbol.Name));
        }
    }
}
