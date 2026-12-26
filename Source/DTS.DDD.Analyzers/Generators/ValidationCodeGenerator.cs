using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace DTS.DDD.Analyzers;

/// <summary>
/// Writes <c>[assembly: UsesValidationCode("Clients.Website-Invalid", "A website starts with https://.")]</c> for each code
/// that the <c>Validate(ValidationErrorBuilder)</c> of a value object adds:
/// <code>
/// errors.Add("A website starts with https://.", nameof(Website), "Clients.Website-Invalid", Website);
/// </code>
/// <para>
/// The generator also reads the methods of the project that <c>Validate</c> passes its builder to, with the constant
/// arguments of the call. <c>Required(errors, Value, "Clients.Name")</c> with <c>errors.Add(text, property, code + "-Required")</c>
/// in its body gives <c>Clients.Name-Required</c>. The generator skips a code that is not built from constants. The generator
/// writes <c>null</c> as the message when the message is not built from constants.
/// </para>
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ValidationCodeGenerator : IIncrementalGenerator
{
    private const string Attribute = "DTS.DDD.Results.UsesValidationCodeAttribute";

    // Values of the parameters of a method for one call. Null for a parameter without a constant value.
    private static readonly Dictionary<IParameterSymbol, string?> NoArguments = new(SymbolEqualityComparer.Default);

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var codes = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => node is MethodDeclarationSyntax { Identifier.ValueText: "Validate", ParameterList.Parameters.Count: 1 } method
                    && method.Modifiers.Any(SyntaxKind.OverrideKeyword),
                transform: static (syntaxContext, cancellationToken) => new EquatableArray<string>(Codes(syntaxContext, cancellationToken)))
            .SelectMany(static (found, _) => found)
            .Collect();

        var available = context.CompilationProvider.Select(static (compilation, _) => compilation.GetTypeByMetadataName(Attribute) is not null);

        context.RegisterSourceOutput(codes.Combine(available), static (production, pair) =>
        {
            if (!pair.Right || pair.Left.IsDefaultOrEmpty)
            {
                return;
            }

            var writer = new CodeWriter().Header();
            writer.Line("// The codes that the value objects of this project add in Validate, for SchemaErrorCodes of DTS.DDD.HotChocolate.");
            foreach (var arguments in pair.Left.Distinct().OrderBy(static arguments => arguments, StringComparer.Ordinal))
            {
                writer.Line("[assembly: global::" + Attribute + "(" + arguments + ")]");
            }

            production.AddSource("DDDToolkitValidationCodes.g.cs", SourceText.From(writer.ToString(), Encoding.UTF8));
        });
    }

    private static IEnumerable<string> Codes(GeneratorSyntaxContext context, CancellationToken cancellationToken)
        => context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is IMethodSymbol method && IsBuilder(method.Parameters[0].Type)
            ? Codes(context.Node, NoArguments, context.SemanticModel.Compilation, [method], cancellationToken)
            : [];

    private static IEnumerable<string> Codes(
        SyntaxNode body, Dictionary<IParameterSymbol, string?> values, Compilation compilation, IReadOnlyList<IMethodSymbol> callers, CancellationToken cancellationToken)
    {
        // A helper can be in another file, so each body has the semantic model of its file.
        var model = compilation.GetSemanticModel(body.SyntaxTree);
        foreach (var call in body.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Target(call, model, cancellationToken) is not { } target)
            {
                continue;
            }

            if (target.Name == "Add" && IsBuilder(target.ContainingType))
            {
                var arguments = Arguments(call, target, values, model);
                if (arguments.FirstOrDefault(static pair => pair.Key.Name == "code").Value is { } code)
                {
                    var message = arguments.First(static pair => pair.Key.Name == "message").Value;
                    yield return SymbolDisplay.FormatLiteral(code, quote: true) + ", " + (message is null ? "null" : SymbolDisplay.FormatLiteral(message, quote: true));
                }

                continue;
            }

            var helper = target.OriginalDefinition;
            if (!helper.Parameters.Any(static parameter => IsBuilder(parameter.Type)) || callers.Contains(helper, SymbolEqualityComparer.Default))
            {
                continue;
            }

            foreach (var declaration in helper.DeclaringSyntaxReferences)
            {
                var inside = Codes(declaration.GetSyntax(cancellationToken), Arguments(call, helper, values, model), compilation, [.. callers, helper], cancellationToken);
                foreach (var code in inside)
                {
                    yield return code;
                }
            }
        }
    }

    // An argument such as Value is a member that another generator writes, so the compiler has no type for it here and
    // reports the method as a candidate.
    private static IMethodSymbol? Target(InvocationExpressionSyntax call, SemanticModel model, CancellationToken cancellationToken)
    {
        var symbol = model.GetSymbolInfo(call, cancellationToken);
        return symbol.Symbol as IMethodSymbol ?? symbol.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault(Accepts);

        bool Accepts(IMethodSymbol candidate)
            => call.ArgumentList.Arguments.Count <= candidate.Parameters.Length
                && candidate.Parameters.Skip(call.ArgumentList.Arguments.Count(static argument => argument.NameColon is null))
                    .All(parameter => parameter.IsOptional || Named(parameter.Name))
                && call.ArgumentList.Arguments.All(argument => argument.NameColon is not { } name
                    || candidate.Parameters.Any(parameter => parameter.Name == name.Name.Identifier.ValueText));

        bool Named(string parameter) => call.ArgumentList.Arguments.Any(argument => argument.NameColon?.Name.Identifier.ValueText == parameter);
    }

    private static bool IsBuilder(ITypeSymbol? type) => type?.ToDisplayString() == "DTS.DDD.Validation.ValidationErrorBuilder";

    private static Dictionary<IParameterSymbol, string?> Arguments(
        InvocationExpressionSyntax call, IMethodSymbol target, Dictionary<IParameterSymbol, string?> values, SemanticModel model)
    {
        var arguments = target.Parameters.ToDictionary<IParameterSymbol, IParameterSymbol, string?>(
            static parameter => parameter,
            static parameter => parameter.HasExplicitDefaultValue ? Text(parameter.ExplicitDefaultValue) : null,
            SymbolEqualityComparer.Default);

        for (var index = 0; index < call.ArgumentList.Arguments.Count; index++)
        {
            var argument = call.ArgumentList.Arguments[index];
            var parameter = argument.NameColon is { } name
                ? target.Parameters.FirstOrDefault(candidate => candidate.Name == name.Name.Identifier.ValueText)
                : target.Parameters.ElementAtOrDefault(index);
            if (parameter is not null)
            {
                arguments[parameter] = Value(argument.Expression, values, model);
            }
        }

        return arguments;
    }

    /// <summary>The text of an expression of constants and of parameters with a constant argument, or null.</summary>
    private static string? Value(ExpressionSyntax expression, Dictionary<IParameterSymbol, string?> values, SemanticModel model)
    {
        if (model.GetConstantValue(expression) is { HasValue: true } constant)
        {
            return Text(constant.Value);
        }

        return expression switch
        {
            ParenthesizedExpressionSyntax inner => Value(inner.Expression, values, model),
            BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } sum
                when model.GetTypeInfo(sum).Type?.SpecialType == SpecialType.System_String
                => Join([Value(sum.Left, values, model), Value(sum.Right, values, model)]),
            InterpolatedStringExpressionSyntax text => Join(text.Contents.Select(part => part switch
            {
                InterpolatedStringTextSyntax literal => literal.TextToken.ValueText,
                InterpolationSyntax { FormatClause: null, AlignmentClause: null } hole => Value(hole.Expression, values, model),
                _ => null,
            })),
            IdentifierNameSyntax name when model.GetSymbolInfo(name).Symbol is IParameterSymbol parameter
                => values.TryGetValue(parameter, out var value) ? value : null,
            _ => null,
        };
    }

    private static string? Join(IEnumerable<string?> parts)
    {
        var all = parts.ToList();
        return all.Contains(null) ? null : string.Concat(all);
    }

    private static string? Text(object? value) => value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
}
