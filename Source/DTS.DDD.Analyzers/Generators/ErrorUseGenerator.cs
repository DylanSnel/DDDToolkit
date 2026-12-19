using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace DTS.DDD.Analyzers;

/// <summary>
/// Writes <c>[assembly: UsesError(typeof(NotFound&lt;Vessel&gt;))]</c> for each closed generic error of
/// <c>DTS.DDD.Results</c> that the source creates with <c>new</c>:
/// <code>
/// return new NotFound&lt;Vessel&gt;(callSign);
/// </code>
/// <para>
/// The generic errors are <c>NotFound&lt;T&gt;</c>, <c>StateConflict&lt;T&gt;</c>, <c>NotActive&lt;T&gt;</c>,
/// <c>Archived&lt;T&gt;</c>, <c>NotArchived&lt;T&gt;</c> and <c>Duplicate&lt;T&gt;</c>. <c>SchemaErrorCodes</c> of
/// DTS.DDD.HotChocolate reads the attributes, because the code of such an error depends on <c>T</c> and has no
/// <c>[ErrorCode]</c> record. The generator skips a target-typed <c>new(...)</c>, a <c>T</c> that is a type
/// parameter, and a <c>T</c> that the assembly attribute cannot name, such as a private nested class.
/// </para>
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ErrorUseGenerator : IIncrementalGenerator
{
    private const string UsesErrorAttribute = "DTS.DDD.Results.UsesErrorAttribute";

    private static readonly string[] GenericErrors = ["NotFound", "StateConflict", "NotActive", "Archived", "NotArchived", "Duplicate"];

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var uses = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => node is ObjectCreationExpressionSyntax creation && IsGenericError(creation.Type),
                transform: static (syntaxContext, cancellationToken) => Describe(syntaxContext, cancellationToken))
            .Where(static use => use is not null)
            .Select(static (use, _) => use!)
            .Collect();

        var available = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(UsesErrorAttribute) is not null);

        context.RegisterSourceOutput(uses.Combine(available), static (production, pair) =>
        {
            if (!pair.Right || pair.Left.IsDefaultOrEmpty)
            {
                return;
            }

            var writer = new CodeWriter().Header();
            writer.Line("// The closed generic errors that this project creates, for SchemaErrorCodes of DTS.DDD.HotChocolate.");
            foreach (var type in pair.Left.Distinct().OrderBy(static type => type, StringComparer.Ordinal))
            {
                writer.Line("[assembly: global::" + UsesErrorAttribute + "(typeof(" + type + "))]");
            }

            production.AddSource("DDDToolkitErrorUses.g.cs", SourceText.From(writer.ToString(), Encoding.UTF8));
        });
    }

    // NotFound<T>, DTS.DDD.Results.NotFound<T> or global::DTS.DDD.Results.NotFound<T>, by its name alone.
    private static bool IsGenericError(TypeSyntax type)
    {
        var name = type switch
        {
            QualifiedNameSyntax qualified => qualified.Right,
            AliasQualifiedNameSyntax aliased => aliased.Name,
            _ => type as SimpleNameSyntax,
        };

        return name is GenericNameSyntax { TypeArgumentList.Arguments.Count: 1 } generic
            && Array.IndexOf(GenericErrors, generic.Identifier.ValueText) >= 0;
    }

    /// <summary>The fully qualified name of the created error, or null when the generator skips it.</summary>
    private static string? Describe(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetTypeInfo(context.Node, cancellationToken).Type is not INamedTypeSymbol { IsGenericType: true } error
            || error.ContainingNamespace?.ToDisplayString() != "DTS.DDD.Results"
            || error.TypeArguments.Length != 1
            || !IsNameable(error.TypeArguments[0], context.SemanticModel.Compilation))
        {
            return null;
        }

        return error.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    // An assembly attribute names only a type without type parameters that the assembly can reach.
    private static bool IsNameable(ITypeSymbol type, Compilation compilation)
    {
        if (type is ITypeParameterSymbol or IErrorTypeSymbol or IDynamicTypeSymbol)
        {
            return false;
        }

        if (type is INamedTypeSymbol named && named.TypeArguments.Any(argument => !IsNameable(argument, compilation)))
        {
            return false;
        }

        if (type is IArrayTypeSymbol array)
        {
            return IsNameable(array.ElementType, compilation);
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal)
            {
                return false;
            }
        }

        return compilation.IsSymbolAccessibleWithin(type, compilation.Assembly);
    }
}
