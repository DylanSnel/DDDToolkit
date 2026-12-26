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
/// <c>[ErrorCode]</c> record. The generator skips a target-typed <c>new(...)</c> and a <c>T</c> that the assembly
/// attribute cannot name, such as a private nested class or a type parameter of a method.
/// </para>
/// <para>
/// A property marked <c>[Unique]</c> gets the attribute for <c>Duplicate&lt;T&gt;</c> of its class, because the unique
/// index refuses with that error and no code creates the error.
/// </para>
/// <para>
/// A generic class of a package, such as <c>ClientService</c> of DTS Pro with six type parameters, creates
/// <c>new NotFound&lt;TContact&gt;(contact)</c>. The generator writes
/// <c>[assembly: TemplateUsesError(typeof(ClientService&lt;,,,,,&gt;), typeof(NotFound&lt;&gt;), "TContact")]</c> into the
/// package. <c>SchemaErrorCodes</c> closes <c>NotFound&lt;&gt;</c> over the type argument that a class of the application gives
/// for <c>TContact</c>.
/// </para>
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ErrorUseGenerator : IIncrementalGenerator
{
    private const string UsesErrorAttribute = "DTS.DDD.Results.UsesErrorAttribute";

    private const string TemplateUsesErrorAttribute = "DTS.DDD.Results.TemplateUsesErrorAttribute";

    private const string UniqueAttribute = "DTS.DDD.Results.UniqueAttribute";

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

        var duplicates = context.SyntaxProvider.ForAttributeWithMetadataName(
                UniqueAttribute,
                predicate: static (_, _) => true,
                transform: static (syntaxContext, _) => syntaxContext.TargetSymbol.ContainingType is { } type && IsNameable(type, syntaxContext.SemanticModel.Compilation)
                    ? UsesErrorAttribute + "(typeof(global::DTS.DDD.Results.Duplicate<" + type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + ">))"
                    : null)
            .Where(static use => use is not null)
            .Select(static (use, _) => use!)
            .Collect();

        var available = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(UsesErrorAttribute) is not null);

        context.RegisterSourceOutput(uses.Combine(duplicates).Select(static (pair, _) => pair.Left.AddRange(pair.Right)).Combine(available), static (production, pair) =>
        {
            if (!pair.Right || pair.Left.IsDefaultOrEmpty)
            {
                return;
            }

            var writer = new CodeWriter().Header();
            writer.Line("// The closed generic errors that this project creates, for SchemaErrorCodes of DTS.DDD.HotChocolate.");
            foreach (var attribute in pair.Left.Distinct().OrderBy(static attribute => attribute, StringComparer.Ordinal))
            {
                writer.Line("[assembly: global::" + attribute + "]");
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

    /// <summary>The attribute for the created error, or null when the generator skips the error.</summary>
    private static string? Describe(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetTypeInfo(context.Node, cancellationToken).Type is not INamedTypeSymbol { IsGenericType: true } error
            || error.ContainingNamespace?.ToDisplayString() != "DTS.DDD.Results"
            || error.TypeArguments.Length != 1)
        {
            return null;
        }

        var compilation = context.SemanticModel.Compilation;
        return IsNameable(error.TypeArguments[0], compilation)
            ? UsesErrorAttribute + "(typeof(" + error.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "))"
            : DescribeTemplate(error, context.SemanticModel.GetEnclosingSymbol(context.Node.SpanStart, cancellationToken)?.ContainingType, compilation);
    }

    /// <summary>
    /// The attribute for an error about a type parameter of the class around it, <c>NotFound&lt;TClient&gt;</c>, or about a
    /// generic type closed over such type parameters, <c>NotFound&lt;RoleGrant&lt;TSeatId, TRoleId&gt;&gt;</c>.
    /// </summary>
    private static string? DescribeTemplate(INamedTypeSymbol error, INamedTypeSymbol? template, Compilation compilation)
    {
        var subject = error.TypeArguments[0] as INamedTypeSymbol;
        var arguments = subject is null ? error.TypeArguments : subject.TypeArguments;
        if (template is not { IsGenericType: true, ContainingType: null }
            || !IsNameable(template.ConstructUnboundGenericType(), compilation)
            || (subject is not null && (subject.ContainingType is not null || !IsNameable(subject.ConstructUnboundGenericType(), compilation)))
            || arguments.Any(argument => !template.TypeParameters.Contains(argument, SymbolEqualityComparer.Default)))
        {
            return null;
        }

        return TemplateUsesErrorAttribute
            + "(typeof(" + Unbound(template) + "), typeof(" + Unbound(error) + "), "
            + string.Join(", ", arguments.Select(static argument => "\"" + argument.Name + "\""))
            + (subject is null ? string.Empty : ", Subject = typeof(" + Unbound(subject) + ")")
            + ")";
    }

    private static string Unbound(INamedTypeSymbol type)
        => type.ConstructUnboundGenericType().ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    // An assembly attribute names only a type without type parameters that the assembly can reach.
    private static bool IsNameable(ITypeSymbol type, Compilation compilation)
    {
        if (type is ITypeParameterSymbol or IErrorTypeSymbol or IDynamicTypeSymbol)
        {
            return false;
        }

        if (type is INamedTypeSymbol { IsUnboundGenericType: false } named && named.TypeArguments.Any(argument => !IsNameable(argument, compilation)))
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
