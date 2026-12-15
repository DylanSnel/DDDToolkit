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
/// Writes <c>PrintMembers</c> for a <c>partial record</c> with a member marked <c>[Secret]</c>:
/// <code>
/// public sealed partial record AcceptInvitationCommand([Secret] string Token, string Source);
/// </code>
/// <para>
/// The compiler builds <c>ToString()</c> of a record from <c>PrintMembers</c>. The generated method prints the same
/// members in the same order as the compiler's method, and prints <c>***</c> for the value of a member with
/// <c>[Secret]</c>: <c>AcceptInvitationCommand { Token = ***, Source = mail }</c>. A record that derives from another
/// record prints the base's members first, through <c>base.PrintMembers</c>.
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
    private const string AttributeName = "Secret";

    /// <inheritdoc />
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var records = context.SyntaxProvider.ForAttributeWithMetadataName(
            KnownTypes.SecretAttribute,
            predicate: static (node, _) => node is PropertyDeclarationSyntax or VariableDeclaratorSyntax or ParameterSyntax,
            transform: static (syntaxContext, cancellationToken) => Describe(syntaxContext.TargetSymbol, cancellationToken))
            .Where(static record => record is not null)
            .Select(static (record, _) => record!);

        // Each marked member of a record gives the same definition, so the record is written once.
        context.RegisterSourceOutput(records.Collect(), static (production, all) =>
        {
            foreach (var record in all.Distinct())
            {
                record.Diagnostics.ReportAll(production);
                if (record.CanGenerate)
                {
                    production.AddSource(record.Type.HintName("Secret"), SourceText.From(Write(record), Encoding.UTF8));
                }
            }
        });
    }

    private static SecretRecordDefinition? Describe(ISymbol member, CancellationToken cancellationToken)
    {
        var symbol = member switch
        {
            IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } constructor } => constructor.ContainingType,
            IPropertySymbol or IFieldSymbol => member.ContainingType,
            _ => null,
        };

        if (symbol is not { IsRecord: true } || DeclaresPrinting(symbol))
        {
            return null;
        }

        var members = PrintedMembers(symbol);
        if (!members.Any(static printed => printed.IsSecret))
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
            diagnostics.Add(DiagnosticInfo.Create(DiagnosticDescriptors.TypeShouldBePartial, type.Location, type.Name, AttributeName));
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
    private static List<PrintedMember> PrintedMembers(INamedTypeSymbol symbol)
    {
        var secrets = new HashSet<string>(
            symbol.InstanceConstructors
                .SelectMany(static constructor => constructor.Parameters)
                .Where(IsSecret)
                .Select(static parameter => parameter.Name));

        var members = new List<PrintedMember>();
        foreach (var member in symbol.GetMembers())
        {
            if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public || member.IsImplicitlyDeclared && member is not IPropertySymbol)
            {
                continue;
            }

            switch (member)
            {
                case IFieldSymbol { AssociatedSymbol: null } field:
                    members.Add(new PrintedMember(field.Name, IsSecret(field) || secrets.Contains(field.Name)));
                    break;
                case IPropertySymbol { IsIndexer: false, IsOverride: false, GetMethod: not null } property:
                    members.Add(new PrintedMember(property.Name, IsSecret(property) || secrets.Contains(property.Name)));
                    break;
            }
        }

        return members;
    }

    private static bool IsSecret(ISymbol symbol)
        => symbol.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() == KnownTypes.SecretAttribute);

    // The signature the compiler asks of a declared PrintMembers: private in a sealed record or a record struct,
    // protected virtual in a record without a base record, and protected override in a record with a base record.
    private static string Signature(INamedTypeSymbol symbol)
    {
        const string Rest = "bool PrintMembers(global::System.Text.StringBuilder builder)";
        if (symbol.BaseType is { IsRecord: true })
        {
            return "protected override " + Rest;
        }

        return symbol.IsValueType || symbol.IsSealed ? "private " + Rest : "protected virtual " + Rest;
    }

    private static string Write(SecretRecordDefinition record)
    {
        var writer = new CodeWriter().Header();
        using (writer.TypeScope(record.Type))
        {
            using (writer.Block(record.Type.PartialHeader))
            {
                writer.Line("/// <summary>Prints the members as the compiler does, with *** for each member marked [Secret].</summary>");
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
                        writer.Line(member.IsSecret
                            ? "builder.Append(\"***\");"
                            : "builder.Append((object?)this.@" + member.Name + ");");
                    }

                    writer.Line("return true;");
                }
            }
        }

        return writer.ToString();
    }
}

/// <summary>What <see cref="SecretGenerator"/> writes for one record.</summary>
internal sealed record SecretRecordDefinition(
    TypeDeclarationInfo Type,
    string Signature,
    bool DerivesFromRecord,
    EquatableArray<PrintedMember> Members,
    bool CanGenerate,
    EquatableArray<DiagnosticInfo> Diagnostics);

/// <summary>A member that <c>PrintMembers</c> prints, and whether it prints <c>***</c> for its value.</summary>
internal sealed record PrintedMember(string Name, bool IsSecret);
