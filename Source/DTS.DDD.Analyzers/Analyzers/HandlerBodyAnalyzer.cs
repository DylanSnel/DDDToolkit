using System;
using System.Collections.Immutable;
using System.Linq;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace DTS.DDD.Analyzers.Analyzers;

/// <summary>
/// Reads the body of <c>Handle</c> in a handler of the toolkit's mediator.
/// <list type="bullet">
/// <item>DDD00120: an <c>==</c>, <c>!=</c> or <c>Equals</c> with the caller's id on one side and a member of the
/// request on the other. The caller's id is <c>ICurrentUser.Id</c>, <c>ICurrentUser.IdOrNull</c>,
/// the properties that the generator writes for an id marked <c>[UserId]</c>, <c>IOwnedByCurrentUser&lt;T&gt;.Find</c>, DTS Pro's <c>CurrentTenant.Seat</c> and <c>SeatOrNull</c>, a value
/// built from one of these or from the <c>ICurrentUser</c> itself, and a local that one of these initializes.</item>
/// <item>DDD00121: a <c>throw</c> of an <c>ErrorException</c> in a handler whose response is <c>Result</c> or
/// <c>Result&lt;T&gt;</c>. A throw inside a lambda or a local function is left alone, because that code may run
/// outside the handler.</item>
/// </list>
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HandlerBodyAnalyzer : DiagnosticAnalyzer
{
    private const string MediatorNamespace = "DTS.DDD.Mediator";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [DiagnosticDescriptors.CallerComparedByHand, DiagnosticDescriptors.ErrorThrownInResultHandler];

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(static start =>
        {
            var sender = start.Compilation.GetTypeByMetadataName(KnownTypes.MediatorSender);
            if (sender is null)
            {
                return;
            }

            var types = new Types(
                sender.ContainingAssembly,
                start.Compilation.GetTypeByMetadataName(KnownTypes.CurrentUser),
                start.Compilation.GetTypeByMetadataName(KnownTypes.OwnedByCurrentUserInterface),
                start.Compilation.GetTypeByMetadataName(KnownTypes.UserIdInterface),
                start.Compilation.GetTypeByMetadataName(KnownTypes.ErrorException),
                start.Compilation.GetTypeByMetadataName(KnownTypes.Result),
                start.Compilation.GetTypeByMetadataName(KnownTypes.ResultOfT));

            start.RegisterOperationBlockStartAction(block =>
            {
                if (block.OwningSymbol is not IMethodSymbol { Name: "Handle", IsStatic: false, Parameters.Length: > 0 } method
                    || HandlerOf(method, types.Library) is not { TypeArguments.Length: > 0 } handler)
                {
                    return;
                }

                var request = method.Parameters[0];
                block.RegisterOperationAction(operation => AnalyzeComparison(operation, request, types), OperationKind.Binary, OperationKind.Invocation);

                if (types.ErrorException is not null && AnswersResult(handler, types))
                {
                    block.RegisterOperationAction(operation => AnalyzeThrow(operation, types.ErrorException), OperationKind.Throw);
                }
            });
        });
    }

    private static void AnalyzeComparison(OperationAnalysisContext context, IParameterSymbol request, Types types)
    {
        var (left, right) = context.Operation switch
        {
            IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals or BinaryOperatorKind.NotEquals } binary => (binary.LeftOperand, binary.RightOperand),
            IInvocationOperation { TargetMethod.Name: "Equals", Instance: { } instance, Arguments.Length: 1 } call => (instance, call.Arguments[0].Value),
            IInvocationOperation { TargetMethod: { Name: "Equals", IsStatic: true }, Arguments.Length: 2 } call => (call.Arguments[0].Value, call.Arguments[1].Value),
            _ => (null, null),
        };

        if (left is null || right is null)
        {
            return;
        }

        var member = MemberOfRequest(left, request) is { } onLeft && IsCallers(right, types)
            ? onLeft
            : MemberOfRequest(right, request) is { } onRight && IsCallers(left, types) ? onRight : null;

        if (member is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.CallerComparedByHand, context.Operation.Syntax.GetLocation(), member.Name));
        }
    }

    private static void AnalyzeThrow(OperationAnalysisContext context, INamedTypeSymbol errorException)
    {
        var thrown = (IThrowOperation)context.Operation;
        var exception = Unwrap(thrown.Exception);
        if (exception is null || !SymbolEqualityComparer.Default.Equals(exception.Type, errorException) || InNestedFunction(thrown))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(DiagnosticDescriptors.ErrorThrownInResultHandler, thrown.Syntax.GetLocation()));
    }

    /// <summary>The member of the request that <paramref name="operation"/> reads, as <c>request.Seat</c> or <c>request.Seat.Value</c>.</summary>
    private static ISymbol? MemberOfRequest(IOperation operation, IParameterSymbol request)
    {
        ISymbol? member = null;
        for (var current = Unwrap(operation); current is not null;)
        {
            switch (current)
            {
                case IPropertyReferenceOperation property:
                    member = IsNullableValue(property.Property) ? member : property.Property;
                    current = Unwrap(property.Instance);
                    continue;
                case IFieldReferenceOperation field:
                    member = field.Field;
                    current = Unwrap(field.Instance);
                    continue;
                case IParameterReferenceOperation parameter when SymbolEqualityComparer.Default.Equals(parameter.Parameter, request):
                    return member;
                default:
                    return null;
            }
        }

        return null;
    }

    /// <summary>Whether <paramref name="operation"/> is the caller's id, or a value built from it.</summary>
    private static bool IsCallers(IOperation? operation, Types types, int depth = 0)
    {
        operation = Unwrap(operation);
        if (operation is null || depth > 8)
        {
            return false;
        }

        switch (operation)
        {
            case IPropertyReferenceOperation { Instance: { } instance } member when IsCallers(instance, types, depth + 1):
                // A member of a value built from the caller's id, such as me.Value of an id.
                return member.Property.Type.SpecialType != SpecialType.System_Boolean;

            case IPropertyReferenceOperation { Property.Name: "Id" or "IdOrNull" } id when IsCurrentUser(id.Property.ContainingType, types):
                return true;

            case IPropertyReferenceOperation { Instance: { } user } userId when IsCurrentUser(user.Type, types) && IsUserId(userId.Property.Type, types):
                // user.UserId and user.UserIdOrNull, the extension properties that the generator writes for [UserId].
                return true;

            case IPropertyReferenceOperation { Property.Name: "Seat" or "SeatOrNull" } seat
                when seat.Property.ContainingType is { Name: KnownTypes.CurrentTenantName, Arity: 2 }:
                return true;

            case IInvocationOperation call:
                if (call.TargetMethod.Name == "Find" && types.OwnedByCurrentUser is not null
                    && SymbolEqualityComparer.Default.Equals(call.TargetMethod.ContainingType.OriginalDefinition, types.OwnedByCurrentUser))
                {
                    return true;
                }

                return call.Arguments.Any(argument => IsCurrentUser(argument.Value.Type, types) || IsCallers(argument.Value, types, depth + 1));

            case IObjectCreationOperation creation:
                return creation.Arguments.Any(argument => IsCallers(argument.Value, types, depth + 1));

            case ILocalReferenceOperation local:
                return InitializerOf(local) is { } initializer && IsCallers(initializer, types, depth + 1);

            default:
                return false;
        }
    }

    /// <summary>The value a local is declared with, as <c>var me = user.Id;</c>.</summary>
    private static IOperation? InitializerOf(ILocalReferenceOperation local)
    {
        if (local.Local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not VariableDeclaratorSyntax { Initializer.Value: { } value }
            || local.SemanticModel is not { } model
            || value.SyntaxTree != model.SyntaxTree)
        {
            return null;
        }

        return model.GetOperation(value);
    }

    private static bool IsUserId(ITypeSymbol type, Types types)
    {
        if (types.UserId is null)
        {
            return false;
        }

        var value = type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : type;
        return value.AllInterfaces.Any(implemented => SymbolEqualityComparer.Default.Equals(implemented.OriginalDefinition, types.UserId));
    }

    private static bool IsCurrentUser(ITypeSymbol? type, Types types)
        => types.CurrentUser is not null
           && type is not null
           && (SymbolEqualityComparer.Default.Equals(type, types.CurrentUser)
               || type.AllInterfaces.Any(implemented => SymbolEqualityComparer.Default.Equals(implemented, types.CurrentUser)));

    private static bool IsNullableValue(IPropertySymbol property)
        => property.Name == "Value" && property.ContainingType.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;

    private static IOperation? Unwrap(IOperation? operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }

    private static bool InNestedFunction(IOperation operation)
    {
        for (var parent = operation.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the handler's response, its second type argument, is <c>Result</c> or <c>Result&lt;T&gt;</c>.</summary>
    private static bool AnswersResult(INamedTypeSymbol handler, Types types)
        => handler.TypeArguments.Length > 1
           && handler.TypeArguments[1] is INamedTypeSymbol response
           && (SymbolEqualityComparer.Default.Equals(response, types.Result)
               || SymbolEqualityComparer.Default.Equals(response.OriginalDefinition, types.ResultOfT));

    /// <summary>The handler interface of the mediator whose <c>Handle</c> <paramref name="method"/> implements, or null.</summary>
    private static INamedTypeSymbol? HandlerOf(IMethodSymbol method, IAssemblySymbol library)
    {
        foreach (var implemented in method.ContainingType.AllInterfaces)
        {
            if (!IsHandler(implemented, library))
            {
                continue;
            }

            foreach (var member in implemented.GetMembers("Handle"))
            {
                if (method.ContainingType.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation
                    && SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, method.OriginalDefinition))
                {
                    return implemented;
                }
            }
        }

        return null;
    }

    private static bool IsHandler(INamedTypeSymbol type, IAssemblySymbol library)
        => type.Name.EndsWith("Handler", StringComparison.Ordinal)
           && !type.Name.StartsWith("INotification", StringComparison.Ordinal)
           && SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, library)
           && type.ContainingNamespace?.ToDisplayString() == MediatorNamespace;

    private sealed record Types(
        IAssemblySymbol Library,
        INamedTypeSymbol? CurrentUser,
        INamedTypeSymbol? OwnedByCurrentUser,
        INamedTypeSymbol? UserId,
        INamedTypeSymbol? ErrorException,
        INamedTypeSymbol? Result,
        INamedTypeSymbol? ResultOfT);
}
