namespace DTS.DDD.Analyzers.Tests.Integrations;

/// <summary>DDD00132: a node id that is written from a bare Guid, which the serializer of an identifier refuses for some values.</summary>
public class BareGuidNodeIdDiagnosticTests
{
    private static GeneratorRunOutcome Run(string expression)
        => GeneratorTestHost.Create(
            $$"""
            using System;
            using DTS.DDD.Abstractions.Attributes;
            using HotChocolate.Types.Relay;

            namespace Harbor.Audit;

            [EntityId<Guid>("REC")]
            public readonly partial record struct RecordId;

            public static class Subjects
            {
                public static string? Of(INodeIdSerializer ids, DefaultNodeIdSerializer standard, Guid key, object boxed)
                    => {{expression}};
            }
            """)
            .WithHotChocolate()
            .WithAnalyzers(new DTS.DDD.HotChocolate.Analyzers.BareGuidNodeIdAnalyzer())
            .RunCore();

    [Theory]
    [InlineData("ids.Format(\"Board\", key)")]
    [InlineData("ids.Format(\"Board\", new RecordId(key).Value)")]
    [InlineData("ids.Format(internalId: key, typeName: \"Board\")")]
    [InlineData("standard.Format(\"Board\", key)")]
    public void A_Guid_is_reported(string expression)
        => Run(expression).ShouldHaveDiagnostic("DDD00132", at: expression);

    [Theory]
    [InlineData("ids.Format(\"Board\", new RecordId(key))")]
    [InlineData("ids.Format(\"Board\", \"north\")")]
    [InlineData("ids.Format(\"Board\", boxed)")]
    [InlineData("string.Format(\"{0}\", key)")]
    public void An_identifier_and_another_Format_are_not_reported(string expression)
        => Run(expression).AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00132");
}
