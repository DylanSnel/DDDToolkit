namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// A closed generic error that the source creates with <c>new</c>, such as <c>new NotFound&lt;Seat&gt;(id)</c>, gets
/// <c>[assembly: UsesError(typeof(NotFound&lt;Seat&gt;))]</c> from the generator, once per type.
/// </summary>
public class ErrorUseGenerationTests
{
    private const string Preamble = "using DTS.DDD.Results;\n\nnamespace Shop;\n\n";

    private static GeneratorRunOutcome Run(string source) => GeneratorTestHost.Create(Preamble + source).RunCore();

    [Fact]
    public void Each_closed_generic_error_gets_one_attribute()
    {
        var result = Run(
            """
            public sealed class Seat
            {
                public static Error Missing(int id) => new NotFound<Seat>(id);
                public static Error Gone() => new DTS.DDD.Results.NotFound<Seat>();
                public static Error Suspended() => new StateConflict<Seat>("suspended", "grant");
            }
            """);

        result.ShouldCompile();
        var source = result.Source("DDDToolkitErrorUses");
        source.Should().Contain("[assembly: global::DTS.DDD.Results.UsesErrorAttribute(typeof(global::DTS.DDD.Results.NotFound<global::Shop.Seat>))]");
        source.Should().Contain("[assembly: global::DTS.DDD.Results.UsesErrorAttribute(typeof(global::DTS.DDD.Results.StateConflict<global::Shop.Seat>))]");
        source.Split("NotFound<").Should().HaveCount(2);
    }

    [Fact]
    public void A_type_parameter_a_private_type_and_a_target_typed_new_get_no_attribute()
    {
        var result = Run(
            """
            public sealed class Harbor
            {
                private sealed class Secret;

                public static Error Of<T>() => new NotFound<T>();
                public static Error Hidden() => new NotFound<Secret>();
                public static NotFound<Harbor> Typed() => new();
            }
            """);

        result.ShouldCompile();
        result.HintNames.Should().NotContain("DDDToolkitErrorUses");
    }
}
