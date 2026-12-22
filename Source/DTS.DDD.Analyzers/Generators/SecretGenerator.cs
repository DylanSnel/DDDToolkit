using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace DTS.DDD.Analyzers;

/// <summary>
/// Writes <c>PrintMembers</c> for a <c>partial record</c> with a member marked <c>[Secret]</c>, <c>[Mask]</c> or
/// <c>[MaskEmail]</c>:
/// <code>
/// public sealed partial record AcceptInvitationCommand([Secret] string Token, [MaskEmail] string Email);
/// </code>
/// <para>
/// The compiler builds <c>ToString()</c> of a record from <c>PrintMembers</c>. The generated method prints the same
/// members in the same order as the compiler's method. It prints <c>***</c> for the value of a member with
/// <c>[Secret]</c>, and the form of <c>Masking</c> for a member with <c>[Mask]</c> or <c>[MaskEmail]</c>:
/// <c>AcceptInvitationCommand { Token = ***, Email = a***@harborworks.test }</c>. <c>[Secret]</c> wins over a mask on
/// the same member, and <c>[MaskEmail]</c> wins over <c>[Mask]</c>. A record that derives from another record prints the base's members first, through
/// <c>base.PrintMembers</c>.
/// </para>
/// <para>
/// The generator writes nothing for a type that is no record, for a record that declares <c>ToString</c> or
/// <c>PrintMembers</c>, and for a record whose marked members are not printed, such as a private property.
/// </para>
/// <list type="bullet">
///   <item><description>DDD00005: the record is not <c>partial</c>.</description></item>
/// </list>
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class SecretGenerator : IIncrementalGenerator
{
    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var secrets = Marked(context, KnownTypes.SecretAttribute);
        var masks = Marked(context, KnownTypes.MaskAttribute);
        var emails = Marked(context, KnownTypes.MaskEmailAttribute);

        // A record whose member has a type marked [Secret], [Mask] or [MaskEmail], such as an EmailAddress, and no
        // attribute on the member itself.
        var holders = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => node is RecordDeclarationSyntax,
                transform: static (syntaxContext, cancellationToken) =>
                    syntaxContext.SemanticModel.GetDeclaredSymbol(syntaxContext.Node, cancellationToken) is INamedTypeSymbol record
                        ? DescribeRecord(record, cancellationToken)
                        : null)
            .Where(static record => record is not null)
            .Select(static (record, _) => record!)
            .Collect();

        // Each marked member of a record gives the same definition, so the record is written once.
        context.RegisterSourceOutput(secrets.Combine(masks).Combine(emails).Combine(holders), static (production, all) =>
        {
            foreach (var record in all.Left.Left.Left.Concat(all.Left.Left.Right).Concat(all.Left.Right).Concat(all.Right).Distinct())
            {
                record.Diagnostics.ReportAll(production);
                if (record.CanGenerate)
                {
                    production.AddSource(record.Type.HintName("Secret"), SourceText.From(Write(record), Encoding.UTF8));
                }
            }
        });
    }

    private static IncrementalValueProvider<ImmutableArray<SecretRecordDefinition>> Marked(
        IncrementalGeneratorInitializationContext context,
        string attribute)
        => context.SyntaxProvider.ForAttributeWithMetadataName(
                attribute,
                predicate: static (node, _) => node is PropertyDeclarationSyntax or VariableDeclaratorSyntax or ParameterSyntax,
                transform: static (syntaxContext, cancellationToken) => Describe(syntaxContext.TargetSymbol, cancellationToken))
            .Where(static record => record is not null)
            .Select(static (record, _) => record!)
            .Collect();

    private static SecretRecordDefinition? Describe(ISymbol member, CancellationToken cancellationToken)
    {
        var symbol = member switch
        {
            IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } constructor } => constructor.ContainingType,
            IPropertySymbol or IFieldSymbol => member.ContainingType,
            _ => null,
        };

        return symbol is null ? null : DescribeRecord(symbol, cancellationToken);
    }

    private static SecretRecordDefinition? DescribeRecord(INamedTypeSymbol symbol, CancellationToken cancellationToken)
    {
        if (symbol is not { IsRecord: true } || DeclaresPrinting(symbol))
        {
            return null;
        }

        var members = PrintedMembers(symbol);
        if (members.All(static printed => printed.Form == PrintForm.Plain))
        {
            return null;
        }

        var syntax = symbol.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax(cancellationToken))
            .OfType<TypeDeclarationSyntax>()
            .First();
        var type = DefinitionFactory.CreateTypeInfo(symbol, syntax) with
        {
            TypeParameters = symbol.TypeParameters.Select(static parameter => parameter.Name).ToEquatableArray(),
        };

        var diagnostics = new List<DiagnosticInfo>();
        if (!type.IsPartial)
        {
            var attributeName = members.Any(static printed => printed.Form == PrintForm.Secret) ? "Secret" : "Mask";
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.TypeShouldBePartial, type.Location, type.Name, attributeName));
        }

        return new SecretRecordDefinition(
            type,
            Signature(symbol),
            DerivesFromRecord: symbol.BaseType is { IsRecord: true },
            members.ToEquatableArray(),
            CanGenerate: type.IsPartial,
            diagnostics.ToEquatableArray());
    }

    // A declaration of ToString or PrintMembers that the author wrote. The compiler then keeps the author's method.
    private static bool DeclaresPrinting(INamedTypeSymbol symbol)
        => symbol.GetMembers("ToString").Concat(symbol.GetMembers("PrintMembers"))
            .OfType<IMethodSymbol>()
            .Any(static method => !method.IsImplicitlyDeclared && (method.Name != "ToString" || method.Parameters.Length == 0));

    // The members the compiler prints, in the order of declaration: every public instance field, and every public
    // instance property with a get accessor that is no indexer and no override. EqualityContract is protected.
    // An attribute on a positional parameter counts for the property of the same name.
    private static List<PrintedMember> PrintedMembers(INamedTypeSymbol symbol)
    {
        var parameters = new Dictionary<string, PrintedMember>();
        foreach (var parameter in symbol.InstanceConstructors.SelectMany(static constructor => constructor.Parameters))
        {
            var printed = Describe(parameter.Name, parameter);
            if (printed.Form != PrintForm.Plain && !parameters.ContainsKey(parameter.Name))
            {
                parameters.Add(parameter.Name, printed);
            }
        }

        var members = new List<PrintedMember>();
        foreach (var member in symbol.GetMembers())
        {
            if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public || member.IsImplicitlyDeclared && member is not IPropertySymbol)
            {
                continue;
            }

            if (member is IFieldSymbol { AssociatedSymbol: null } or IPropertySymbol { IsIndexer: false, IsOverride: false, GetMethod: not null })
            {
                // The attribute on the member wins, then the one on the positional parameter, then the one on the type.
                var own = Describe(member.Name, member, member.GetAttributes());
                members.Add(own.Form != PrintForm.Plain ? own
                    : parameters.TryGetValue(member.Name, out var fromParameter) ? fromParameter
                    : Describe(member.Name, member));
            }
        }

        return members;
    }

    // [Secret] wins over the masks on the same member, and [MaskEmail] wins over [Mask]. [Mask] keeps 3 characters.
    private static PrintedMember Describe(string name, ISymbol symbol)
    {
        var printed = Describe(name, symbol, symbol.GetAttributes());
        if (printed.Form != PrintForm.Plain || TypeOf(symbol) is not { } type)
        {
            return printed;
        }

        // The type of the member carries the attribute, such as [MaskEmail] on the class EmailAddress.
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            type = nullable.TypeArguments[0];
        }

        return Describe(name, symbol, type.GetAttributes());
    }

    private static ITypeSymbol? TypeOf(ISymbol symbol) => symbol switch
    {
        IParameterSymbol parameter => parameter.Type,
        IPropertySymbol property => property.Type,
        IFieldSymbol field => field.Type,
        _ => null,
    };

    private static PrintedMember Describe(string name, ISymbol symbol, ImmutableArray<AttributeData> attributes)
    {
        if (Has(attributes, KnownTypes.SecretAttribute))
        {
            return new PrintedMember(name, PrintForm.Secret, 0);
        }

        if (Has(attributes, KnownTypes.MaskEmailAttribute))
        {
            return new PrintedMember(name, PrintForm.MaskEmail, 0, ValueOf(symbol));
        }

        var mask = attributes.FirstOrDefault(static attribute => attribute.AttributeClass?.ToDisplayString() == KnownTypes.MaskAttribute);
        if (mask is null)
        {
            return new PrintedMember(name, PrintForm.Plain, 0);
        }

        var keep = mask.ConstructorArguments.Length == 1 && mask.ConstructorArguments[0].Value is int value ? System.Math.Max(0, value) : 3;
        return new PrintedMember(name, PrintForm.MaskStart, keep, ValueOf(symbol));
    }

    // "?.Value" when the member is a single value object that is a record class. The value object generator reports
    // DDD00001 on a struct with [SingleValueObject], so a struct returns null. Null for any other type, whose ToString()
    // gives the text. A record prints its type name in ToString(), so a mask of the ToString() of a value
    // object would keep "EmailAddress { Value = " and hide the value.
    private static string? ValueOf(ISymbol symbol)
    {
        var type = TypeOf(symbol);

        var single = type is { IsReferenceType: true } && type.GetAttributes().Any(static attribute =>
            attribute.AttributeClass?.OriginalDefinition is { } definition
            && definition.ContainingNamespace.ToDisplayString() + "." + definition.MetadataName == KnownTypes.SingleValueObjectAttribute);

        return single ? "?.Value" : null;
    }

    private static bool Has(ImmutableArray<AttributeData> attributes, string name)
        => attributes.Any(attribute => attribute.AttributeClass?.ToDisplayString() == name);

    // The signature the compiler asks of a declared PrintMembers: private in a sealed record or a record struct,
    // protected virtual in a record without a base record, and protected override in a record with a base record.
    private static string Signature(INamedTypeSymbol symbol)
    {
        const string Rest = "bool PrintMembers(global::System.Text.StringBuilder builder)";
        // The value object generators add the base record ValueObject or SingleValueObject<T> in another part, which
        // this generator does not see. A value object therefore overrides PrintMembers.
        if (symbol.BaseType is { IsRecord: true } || IsValueObject(symbol))
        {
            return "protected override " + Rest;
        }

        return symbol.IsValueType || symbol.IsSealed ? "private " + Rest : "protected virtual " + Rest;
    }

    private static bool IsValueObject(INamedTypeSymbol symbol)
        => symbol.IsRecord && !symbol.IsValueType && symbol.GetAttributes().Any(static attribute =>
            attribute.AttributeClass?.OriginalDefinition is { } definition
            && (definition.ContainingNamespace.ToDisplayString() + "." + definition.MetadataName) is KnownTypes.ValueObjectAttribute or KnownTypes.SingleValueObjectAttribute);

    private const string Masking = "global::DTS.DDD.Abstractions.Attributes.Masking";

    private static string Write(SecretRecordDefinition record)
    {
        var writer = new CodeWriter().Header();
        using (writer.TypeScope(record.Type))
        {
            using (writer.Block(record.Type.PartialHeader))
            {
                writer.Line("/// <summary>Prints the members as the compiler does, with *** for [Secret] and the masked form for [Mask].</summary>");
                using (writer.Block(record.Signature))
                {
                    writer.Line("global::System.Runtime.CompilerServices.RuntimeHelpers.EnsureSufficientExecutionStack();");
                    if (record.DerivesFromRecord)
                    {
                        writer.Line("if (base.PrintMembers(builder))");
                        writer.Line("{");
                        writer.Line("    builder.Append(\", \");");
                        writer.Line("}");
                        writer.Line();
                    }

                    for (var index = 0; index < record.Members.Count; index++)
                    {
                        var member = record.Members[index];
                        var separator = index == 0 ? string.Empty : ", ";
                        writer.Line("builder.Append(\"" + separator + member.Name + " = \");");
                        writer.Line(member.Form switch
                        {
                            PrintForm.Secret => "builder.Append(\"***\");",
                            PrintForm.MaskStart => "builder.Append(" + Masking + ".Start(" + Text(member) + ", " + member.Keep + "));",
                            PrintForm.MaskEmail => "builder.Append(" + Masking + ".Email(" + Text(member) + "));",
                            _ => "builder.Append((object?)this.@" + member.Name + ");",
                        });
                    }

                    writer.Line("return true;");
                }
            }
        }

        return writer.ToString();
    }

    // The text a mask hides: the ToString() of the member, or of the Value of a single value object.
    private static string Text(PrintedMember member)
        => "((object?)this.@" + member.Name + (member.Value ?? string.Empty) + ")?.ToString()";
}

/// <summary>What <see cref="SecretGenerator"/> writes for one record.</summary>
internal sealed record SecretRecordDefinition(
    TypeDeclarationInfo Type,
    string Signature,
    bool DerivesFromRecord,
    EquatableArray<PrintedMember> Members,
    bool CanGenerate,
    EquatableArray<DiagnosticInfo> Diagnostics);

/// <summary>A member that <c>PrintMembers</c> prints, and the form of its value.</summary>
/// <param name="Value"><c>?.Value</c> for a single value object that is a record class. The mask reads the value instead of its <c>ToString()</c>. Null for any other type.</param>
internal sealed record PrintedMember(string Name, PrintForm Form, int Keep, string? Value = null);

/// <summary>The form in which <c>PrintMembers</c> prints the value of a member.</summary>
internal enum PrintForm
{
    Plain,
    Secret,
    MaskStart,
    MaskEmail,
}
