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
    public void A_property_marked_unique_gives_the_duplicate_of_its_class()
    {
        var result = Run(
            """
            public sealed record NumberTaken() : ConflictError("Shop.Seat.Number-Taken", "Taken.");

            public sealed class Seat
            {
                [Unique] public int Row { get; private set; }
                [Unique(nameof(Row))] public int Letter { get; private set; }
            }

            public sealed class Table
            {
                [Unique<NumberTaken>] public int Number { get; private set; }
            }
            """);

        result.ShouldCompile();
        var source = result.Source("DDDToolkitErrorUses");
        source.Should().Contain("[assembly: global::DTS.DDD.Results.UsesErrorAttribute(typeof(global::DTS.DDD.Results.Duplicate<global::Shop.Seat>))]");
        source.Split("Duplicate<").Should().HaveCount(2, "the class gets one attribute, and an error of the application gets none");
    }

    [Fact]
    public void A_type_parameter_of_a_method_a_private_type_and_a_target_typed_new_get_no_attribute()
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

    [Fact]
    public void An_error_about_a_type_parameter_of_the_class_names_the_class_and_the_type_parameter()
    {
        var result = Run(
            """
            public sealed class Grant<TSeatId, TRoleId>;

            public class SeatService<TSeat, TSeatId, TRoleId>
            {
                public Error Missing(int id) => new NotFound<TSeat>(id);
                public Error Again() => new NotFound<TSeat>();
                public Error Granted() => new Duplicate<Grant<TSeatId, TRoleId>>();
            }
            """);

        result.ShouldCompile();
        var source = result.Source("DDDToolkitErrorUses");
        source.Should().Contain("[assembly: global::DTS.DDD.Results.TemplateUsesErrorAttribute(typeof(global::Shop.SeatService<,,>), typeof(global::DTS.DDD.Results.NotFound<>), \"TSeat\")]");
        source.Should().Contain("[assembly: global::DTS.DDD.Results.TemplateUsesErrorAttribute(typeof(global::Shop.SeatService<,,>), typeof(global::DTS.DDD.Results.Duplicate<>), \"TSeatId\", \"TRoleId\", Subject = typeof(global::Shop.Grant<,>))]");
        source.Split("NotFound<").Should().HaveCount(2);
    }

    [Fact]
    public void A_private_generic_class_and_a_subject_that_mixes_in_another_type_get_no_attribute()
    {
        var result = Run(
            """
            public sealed class Grant<TSeatId, TRoleId>;

            public class SeatService<TSeatId>
            {
                private sealed class Lookup<TSeat>
                {
                    public Error Missing() => new NotFound<TSeat>();
                }

                public Error Granted() => new Duplicate<Grant<TSeatId, int>>();
                public Error Many() => new NotFound<TSeatId[]>();
            }
            """);

        result.ShouldCompile();
        result.HintNames.Should().NotContain("DDDToolkitErrorUses");
    }
}
