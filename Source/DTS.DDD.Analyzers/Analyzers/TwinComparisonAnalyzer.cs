using System.Collections.Immutable;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace DTS.DDD.Analyzers.Analyzers;

/// <summary>
/// DDD00131: <c>==</c>, <c>!=</c> or <c>Equals</c> between a value object and its always-valid twin, such as an
/// <c>EmailAddress</c> and a <c>ValidEmailAddress</c>. The two are records of different types, so the comparison is false
/// for equal components. An expression tree is not reported, because Entity Framework compares the columns.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TwinComparisonAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.TwinComparedWithPlainValue];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            if (start.Compilation.GetTypeByMetadataName(KnownTypes.AlwaysValid) is not { } alwaysValid)
            {
                return;
            }

            var expression = start.Compilation.GetTypeByMetadataName(KnownTypes.ExpressionOfT);
            start.RegisterOperationAction(operation => Analyze(operation, alwaysValid, expression), OperationKind.Binary, OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol alwaysValid, INamedTypeSymbol? expression)
    {
        var (left, right) = context.Operation switch
        {
            IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals } binary => (binary.LeftOperand, binary.RightOperand),
            IInvocationOperation { TargetMethod: { Name: nameof(Equals), IsStatic: false }, Instance: { } instance, Arguments: { Length: 1 } arguments } => (instance, arguments[0].Value),
            IInvocationOperation { TargetMethod: { Name: nameof(Equals), IsStatic: true, ContainingType.SpecialType: SpecialType.System_Object }, Arguments: { Length: 2 } arguments } => (arguments[0].Value, arguments[1].Value),
            _ => (null, null),
        };

        if (TypeOf(left) is not { } leftType || TypeOf(right) is not { } rightType)
        {
            return;
        }

        var (plain, twin) = IsTwinOf(rightType, leftType, alwaysValid) ? (leftType, rightType) : (rightType, leftType);
        if (!IsTwinOf(twin, plain, alwaysValid) || IsInExpressionTree(context.Operation, expression))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.TwinComparedWithPlainValue, context.Operation.Syntax.GetLocation(), plain.Name, twin.Name));
    }

    /// <summary>The type that the code gives the operand, before a conversion to the parameter type of the comparison.</summary>
    private static ITypeSymbol? TypeOf(IOperation? operand)
    {
        while (operand is IConversionOperation { IsImplicit: true, OperatorMethod: null } conversion)
        {
            operand = conversion.Operand;
        }

        // The receiver of value?.Equals(other) is a placeholder with the type of the value.
        return operand?.Type;
    }

    private static bool IsTwinOf(ITypeSymbol twin, ITypeSymbol plain, INamedTypeSymbol alwaysValid)
        => SymbolEqualityComparer.Default.Equals(twin.BaseType, plain)
           && twin.AllInterfaces.Contains(alwaysValid, SymbolEqualityComparer.Default)
           && !plain.AllInterfaces.Contains(alwaysValid, SymbolEqualityComparer.Default);

    private static bool IsInExpressionTree(IOperation operation, INamedTypeSymbol? expression)
    {
        for (var current = operation.Parent; current is not null; current = current.Parent)
        {
            if (current is IAnonymousFunctionOperation { Parent.Type: { } type }
                && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, expression))
            {
                return true;
            }
        }

        return false;
    }
}
