namespace DTS.DDD.Analyzers.Tests.Integrations;

/// <summary>DDD00123, off by default: <c>[ExtendObjectType]</c> on a root type, where a static method with <c>[Query]</c> is the convention.</summary>
public class OperationTypeExtensionDiagnosticTests
{
    private const string Source =
        """
        using HotChocolate.Language;
        using HotChocolate.Types;

        namespace Harbor.Boards;

        [ExtendObjectType(OperationTypeNames.Query)]
        public sealed class BoardQueries
        {
            public int Boards() => 3;
        }

        [ExtendObjectType("Board")]
        public sealed class BoardExtensions
        {
            public int Size() => 3;
        }
        """;

    private static GeneratorRunOutcome Run(params string[] enabled)
        => GeneratorTestHost.Create(Source)
            .WithHotChocolate()
            .WithEnabled(enabled)
            .WithAnalyzers(new DTS.DDD.HotChocolate.Analyzers.OperationTypeExtensionAnalyzer())
            .RunCore();

    [Fact]
    public void The_diagnostic_is_off_by_default()
        => Run().AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00123");

    [Fact]
    public void Turned_on_it_reports_the_extension_of_a_root_type_only()
        => Run("DDD00123").AnalyzerDiagnostics.Where(diagnostic => diagnostic.Id == "DDD00123")
            .Select(diagnostic => diagnostic.GetMessage())
            .Should().Equal("[ExtendObjectType(\"Query\")] on 'BoardQueries' extends the root type. Write its fields as static methods with [Query] in a static class.");
}
