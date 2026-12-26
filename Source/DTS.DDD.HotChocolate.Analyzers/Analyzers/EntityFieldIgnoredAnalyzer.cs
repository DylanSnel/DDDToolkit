using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace DTS.DDD.HotChocolate.Analyzers;

/// <summary>
/// DDD00130: <c>descriptor.Field(x =&gt; x.Member).Ignore()</c> on an <c>IObjectTypeDescriptor&lt;T&gt;</c> whose <c>T</c>
/// is an entity or aggregate root of the toolkit.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EntityFieldIgnoredAnalyzer : DiagnosticAnalyzer
{
    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [DiagnosticDescriptors.EntityFieldIgnored];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            var typeDescriptor = start.Compilation.GetTypeByMetadataName(KnownTypes.ObjectTypeDescriptorOfT);
            var fieldDescriptor = start.Compilation.GetTypeByMetadataName(KnownTypes.ObjectFieldDescriptor);
            var entity = start.Compilation.GetTypeByMetadataName(KnownTypes.EntityInterface);
            if (typeDescriptor is null || fieldDescriptor is null || entity is null)
            {
                return;
            }

            start.RegisterOperationAction(
                operation => Analyze(operation, typeDescriptor, fieldDescriptor, entity),
                OperationKind.Invocation);
        });
    }

    private static void Analyze(OperationAnalysisContext context, INamedTypeSymbol typeDescriptor, INamedTypeSymbol fieldDescriptor, INamedTypeSymbol entity)
    {
        var invocation = (IInvocationOperation)context.Operation;
        if (invocation.TargetMethod.Name != "Ignore")
        {
            return;
        }

        if (!SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.ContainingType, fieldDescriptor)
            || invocation.Arguments.FirstOrDefault()?.Value.ConstantValue is { HasValue: true, Value: false }
            || Unwrap(invocation.Instance) is not IInvocationOperation { TargetMethod.Name: "Field" } select)
        {
            return;
        }

        if (select.TargetMethod.ContainingType is not { IsGenericType: true } descriptor
            || !SymbolEqualityComparer.Default.Equals(descriptor.OriginalDefinition, typeDescriptor)
            || descriptor.TypeArguments[0] is not INamedTypeSymbol runtimeType
            || !runtimeType.AllInterfaces.Contains(entity, SymbolEqualityComparer.Default)
            || MemberName(select) is not { } member)
        {
            return;
        }

        var owner = context.ContainingSymbol.ContainingType?.Name ?? context.ContainingSymbol.Name;
        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.EntityFieldIgnored, invocation.Syntax.GetLocation(), owner, member, runtimeType.Name));
    }

    /// <summary>The name of the member that the lambda of <c>Field</c> selects; null when it selects none.</summary>
    private static string? MemberName(IInvocationOperation select)
    {
        var lambda = select.Arguments.Select(static argument => Unwrap(argument.Value)).OfType<IAnonymousFunctionOperation>().FirstOrDefault();
        var body = lambda?.Body.Operations.FirstOrDefault() is IReturnOperation { ReturnedValue: { } returned } ? Unwrap(returned) : null;
        return body switch
        {
            IMemberReferenceOperation reference => reference.Member.Name,
            IInvocationOperation call => call.TargetMethod.Name,
            _ => null,
        };
    }

    private static IOperation? Unwrap(IOperation? operation)
    {
        while (true)
        {
            switch (operation)
            {
                case IConversionOperation conversion:
                    operation = conversion.Operand;
                    break;
                case IDelegateCreationOperation creation:
                    operation = creation.Target;
                    break;
                default:
                    return operation;
            }
        }
    }
}
