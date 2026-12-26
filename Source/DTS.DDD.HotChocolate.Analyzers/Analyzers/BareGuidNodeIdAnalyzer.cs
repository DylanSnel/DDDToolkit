using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace DTS.DDD.HotChocolate.Analyzers;

/// <summary>
/// DDD00132: <c>INodeIdSerializer.Format(typeName, id)</c> with a <see cref="System.Guid"/> as the id.
/// </summary>
/// <remarks>
/// The serializer of a toolkit identifier puts a backslash in front of a colon byte (<c>0x3A</c>) of the Guid.
/// HotChocolate's serializer of a bare Guid does not, so the serializer of the identifier refuses that node id.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class BareGuidNodeIdAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.BareGuidNodeId];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            var serializer = start.Compilation.GetTypeByMetadataName(KnownTypes.NodeIdSerializer);
            var guid = start.Compilation.GetTypeByMetadataName("System.Guid");
            if (serializer is null || guid is null)
            {
                return;
            }

            start.RegisterOperationAction(operation => Analyze(operation, serializer, guid), OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol serializer, INamedTypeSymbol guid)
    {
        var invocation = (IInvocationOperation)context.Operation;
        var type = invocation.TargetMethod.ContainingType;
        if (invocation.TargetMethod.Name != "Format"
            || !(SymbolEqualityComparer.Default.Equals(type, serializer) || type.AllInterfaces.Contains(serializer, SymbolEqualityComparer.Default)))
        {
            return;
        }

        foreach (var argument in invocation.Arguments)
        {
            // The parameter is an object, so the operation around the Guid is the boxing conversion.
            var value = argument.Value is IConversionOperation { IsImplicit: true } boxing ? boxing.Operand : argument.Value;
            if (SymbolEqualityComparer.Default.Equals(value.Type, guid))
            {
                context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.BareGuidNodeId, invocation.Syntax.GetLocation(), value.Syntax.ToString()));
            }
        }
    }
}
