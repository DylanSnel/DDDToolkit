using System;
using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DTS.DDD.Analyzers.Analyzers;

/// <summary>
/// DDD00124, off by default: a command of the toolkit's mediator whose name does not end in <c>Command</c>, and a
/// query whose name does not end in <c>Query</c>. An abstract type and an interface are left alone.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RequestNameAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.RequestNameSuffix];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            var commands = new[] { KnownTypes.MediatorBaseCommand, KnownTypes.MediatorBaseStreamCommand }
                .Select(start.Compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>().ToImmutableArray();
            var queries = new[] { KnownTypes.MediatorBaseQuery, KnownTypes.MediatorBaseStreamQuery }
                .Select(start.Compilation.GetTypeByMetadataName).OfType<INamedTypeSymbol>().ToImmutableArray();
            if (commands.IsEmpty && queries.IsEmpty)
            {
                return;
            }

            start.RegisterSymbolAction(symbol => Analyze(symbol, commands, queries), SymbolKind.NamedType);
        });
    }

    private static void Analyze(SymbolAnalysisContext context, ImmutableArray<INamedTypeSymbol> commands, ImmutableArray<INamedTypeSymbol> queries)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.IsAbstract || type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || type.IsImplicitlyDeclared)
        {
            return;
        }

        var kind = Implements(type, commands) ? "Command" : Implements(type, queries) ? "Query" : null;
        if (kind is null || type.Name.EndsWith(kind, StringComparison.Ordinal))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            DiagnosticDescriptors.RequestNameSuffix,
            type.Locations.FirstOrDefault(),
            type.Name,
            kind.ToLowerInvariant(),
            type.Name + kind));
    }

    private static bool Implements(INamedTypeSymbol type, ImmutableArray<INamedTypeSymbol> interfaces)
        => type.AllInterfaces.Any(implemented => interfaces.Contains(implemented, SymbolEqualityComparer.Default));
}
