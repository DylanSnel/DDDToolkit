using System.Text;
using DTS.DDD.Analyzers.Common;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace DTS.DDD.Analyzers;

/// <summary>
/// Marks every <c>[ValueObject]</c> record and its always-valid twin with
/// <c>System.ComponentModel.DataAnnotations.Schema.ComplexTypeAttribute</c>. EF Core then stores the properties of the
/// value object inline in the table of the entity that holds it.
/// <para>
/// The attribute is part of the framework, so a project without Entity Framework writes it too. A shared kernel
/// without DTS.DDD.EntityFramework can then declare a value object that a module stores. A project that cannot name
/// the attribute gets nothing.
/// </para>
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ValueObjectComplexTypeGenerator : IIncrementalGenerator
{
    private const string ComplexTypeAttribute = "System.ComponentModel.DataAnnotations.Schema.ComplexTypeAttribute";

    private const string ComplexTypeUsage = "[global::System.ComponentModel.DataAnnotations.Schema.ComplexType]";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var available = context.CompilationProvider
            .Select(static (compilation, _) => compilation.GetTypeByMetadataName(ComplexTypeAttribute) is not null);
        var valueObjects = context.ValueObjects()
            .Where(static definition => definition.CanGenerate)
            .Combine(available)
            .Where(static pair => pair.Right)
            .Select(static (pair, _) => pair.Left);
        context.RegisterSourceOutput(valueObjects, static (productionContext, definition) => Execute(productionContext, definition));
    }

    private static void Execute(SourceProductionContext context, ValueObjectDefinition definition)
    {
        var type = definition.Type;
        var writer = new CodeWriter().Header();

        using (writer.TypeScope(type))
        {
            writer.Line(ComplexTypeUsage);
            using (writer.Block(type.PartialHeader))
            {
            }

            if (type.HasValidTwin)
            {
                writer.Line();
                writer.Line(ComplexTypeUsage);
                using (writer.Block("partial record " + type.ValidTwinName))
                {
                }
            }
        }

        context.AddSource(type.HintName(".ComplexType"), SourceText.From(writer.ToString(), Encoding.UTF8));
    }
}
