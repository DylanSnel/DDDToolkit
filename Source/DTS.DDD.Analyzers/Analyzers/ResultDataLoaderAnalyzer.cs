using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace DTS.DDD.Analyzers.Analyzers;

/// <summary>
/// DDD00122: a call to <c>LoadAsync</c> on a GreenDonut DataLoader whose value is <c>Result</c> or
/// <c>Result&lt;T&gt;</c>. The analyzer looks GreenDonut up by name and reports nothing in a project without it.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ResultDataLoaderAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.ResultLoadedWithLoadAsync];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            var loader = start.Compilation.GetTypeByMetadataName(KnownTypes.DataLoader);
            var result = start.Compilation.GetTypeByMetadataName(KnownTypes.Result);
            var resultOfT = start.Compilation.GetTypeByMetadataName(KnownTypes.ResultOfT);
            if (loader is null || result is null || resultOfT is null)
            {
                return;
            }

            start.RegisterOperationAction(operation => Analyze(operation, loader, result, resultOfT), OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol loader, INamedTypeSymbol result, INamedTypeSymbol resultOfT)
    {
        var call = (IInvocationOperation)context.Operation;
        if (call.TargetMethod.Name != "LoadAsync")
        {
            return;
        }

        // An instance call names the loader as its instance, an extension method as its first argument.
        var receiver = call.Instance ?? (call.TargetMethod.IsExtensionMethod ? call.Arguments.FirstOrDefault()?.Value : null);
        while (receiver is IConversionOperation conversion)
        {
            receiver = conversion.Operand;
        }

        if (receiver?.Type is not { } type || LoaderOf(type, loader) is not { } implemented)
        {
            return;
        }

        var value = implemented.TypeArguments[1];
        if (SymbolEqualityComparer.Default.Equals(value, result)
            || SymbolEqualityComparer.Default.Equals(value.OriginalDefinition, resultOfT))
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ResultLoadedWithLoadAsync, call.Syntax.GetLocation(), type.Name));
        }
    }

    private static INamedTypeSymbol? LoaderOf(ITypeSymbol type, INamedTypeSymbol loader)
    {
        if (type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, loader))
        {
            return named;
        }

        return type.AllInterfaces.FirstOrDefault(implemented => SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, loader));
    }
}
