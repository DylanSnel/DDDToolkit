namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// The diagnostics of <c>[ErrorCode]</c>: DDD00005 for a record that is not partial, DDD00112 for a type that is no
/// record class deriving from <c>Error</c>, DDD00113 for a placeholder without a property and DDD00114 for two errors
/// with one code. DDD00127 reports a code without a prefix outside a module, DDD00128 a full code with the prefix of
/// another module.
/// </summary>
public class ErrorCodeDiagnosticTests
{
    private const string Preamble = "using DTS.DDD.Abstractions.Attributes;\nusing DTS.DDD.Results;\n\nnamespace Shop;\n\n";

    private static GeneratorRunOutcome Run(string source) => GeneratorTestHost.Create(Preamble + source).RunCore();

    /// <summary>Runs <paramref name="source"/> in a project with <paramref name="module"/> and the MSBuild property <c>DDD_ErrorPrefix</c>.</summary>
    private static GeneratorRunOutcome RunWithPrefix(string prefix, string module, string source)
        => GeneratorTestHost.Create("using DTS.DDD.Abstractions.Attributes;\nusing DTS.DDD.Results;\n\n" + module + "\n\nnamespace Shop;\n\n" + source)
            .WithBuildProperty("DDD_ErrorPrefix", prefix)
            .RunCore();

    /// <summary>Runs <paramref name="source"/> in a project with <paramref name="module"/>, such as <c>[assembly: Module("Billing")]</c>.</summary>
    private static GeneratorRunOutcome RunIn(string module, string source)
        => GeneratorTestHost.Create("using DTS.DDD.Abstractions.Attributes;\nusing DTS.DDD.Results;\n\n" + module + "\n\nnamespace Shop;\n\n" + source).RunCore();

    [Fact]
    public void A_record_that_is_not_partial_is_reported()
    {
        var result = Run(
            """
            [ErrorCode("stock.unknown", "There is no stock with SKU {Sku}.")]
            public sealed record StockUnknown(string Sku) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00005", "StockUnknown");
        result.ShouldNotHaveGeneratedFor("StockUnknown");
    }

    [Theory]
    [InlineData("public sealed partial record StockUnknown(string Sku);")]
    [InlineData("public sealed partial class StockUnknown { public string Sku { get; } = \"\"; }")]
    public void A_type_that_is_no_error_record_is_reported(string declaration)
    {
        var result = Run("[ErrorCode(\"stock.unknown\", \"There is no stock.\")]\n" + declaration);

        result.ShouldHaveDiagnostic("DDD00112", "StockUnknown");
        result.ShouldNotHaveGeneratedFor("StockUnknown");
    }

    [Fact]
    public void A_placeholder_without_a_property_is_reported()
    {
        var result = Run(
            """
            [ErrorCode("stock.unknown", "There is no stock with SKU {Code}.")]
            public sealed partial record StockUnknown(string Sku) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00113", "StockUnknown").GetMessage().Should().Contain("'{Code}'");
        result.ShouldNotHaveGeneratedFor("StockUnknown");
    }

    [Fact]
    public void An_unclosed_placeholder_is_reported()
    {
        var result = Run(
            """
            [ErrorCode("stock.unknown", "There is no stock with SKU {Sku.")]
            public sealed partial record StockUnknown(string Sku) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00113", "StockUnknown");
    }

    [Fact]
    public void Two_errors_with_one_code_are_reported_once_at_the_second()
    {
        var result = Run(
            """
            [ErrorCode("stock.unknown", "There is no stock with SKU {Sku}.")]
            public sealed partial record StockUnknown(string Sku) : NotFoundError;

            [ErrorCode("stock.unknown", "There is no stock called {Name}.")]
            public sealed partial record StockMissing(string Name) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00114", "StockUnknown");
        result.Count("DDD00114").Should().Be(1);
    }

    [Fact]
    public void A_code_without_a_dot_gets_the_name_of_the_module_in_kebab_case()
    {
        var result = RunIn(
            "[assembly: Module(\"SiteDiary\")]",
            """
            [ErrorCode("entry-not-found", "There is no entry {Entry}.")]
            public sealed partial record EntryNotFound(string Entry) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
        result.Source("EntryNotFound").Should().Contain("Code => \"site-diary.entry-not-found\"");
    }

    [Fact]
    public void ErrorPrefix_on_the_module_wins_over_its_name()
    {
        var result = RunIn(
            "[assembly: Module(\"Billing\", ErrorPrefix = \"invoicing\")]",
            """
            [ErrorCode("account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
        result.Source("AccountNotFound").Should().Contain("Code => \"invoicing.account-not-found\"");
    }

    [Fact]
    public void A_code_without_a_dot_outside_a_module_is_reported()
    {
        var result = Run(
            """
            [ErrorCode("unknown", "There is no stock with SKU {Sku}.")]
            public sealed partial record StockUnknown(string Sku) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00127", "StockUnknown");
        result.ShouldNotHaveGeneratedFor("StockUnknown");
    }

    [Fact]
    public void A_full_code_with_another_prefix_than_the_module_is_reported()
    {
        var result = RunIn(
            "[assembly: Module(\"Billing\")]",
            """
            [ErrorCode("accounts.account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00128", "AccountNotFound").GetMessage().Should().Contain("'billing.'");
        result.Source("AccountNotFound").Should().Contain("Code => \"accounts.account-not-found\"");
    }

    [Fact]
    public void A_full_code_with_the_prefix_of_the_module_is_not_reported()
    {
        var result = RunIn(
            "[assembly: Module(\"Billing\")]",
            """
            [ErrorCode("billing.account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
    }

    [Fact]
    public void A_full_code_with_the_prefix_of_DDD_ErrorPrefix_is_not_reported_in_a_module()
    {
        var result = RunWithPrefix(
            "harbor",
            "[assembly: Module(\"Billing\")]",
            """
            [ErrorCode("harbor.account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
        result.Source("AccountNotFound").Should().Contain("Code => \"harbor.account-not-found\"");
    }

    [Fact]
    public void DDD_ErrorPrefix_goes_before_a_code_without_a_dot_and_into_the_assembly()
    {
        var result = RunWithPrefix(
            " harbor. ",
            "[assembly: Module(\"Billing\")]",
            """
            [ErrorCode("account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
        result.Source("AccountNotFound").Should().Contain("Code => \"harbor.account-not-found\"");
        result.Source("DDDToolkitErrorPrefix").Should().Contain("AssemblyMetadata(\"DDD_ErrorPrefix\", \"harbor\")");
    }

    [Fact]
    public void DDD_ErrorPrefix_gives_a_project_that_is_no_module_a_prefix()
    {
        var result = RunWithPrefix(
            "harbor",
            string.Empty,
            """
            [ErrorCode("unknown", "There is no stock with SKU {Sku}.")]
            public sealed partial record StockUnknown(string Sku) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
        result.Source("StockUnknown").Should().Contain("Code => \"harbor.unknown\"");
    }

    [Fact]
    public void A_full_code_with_another_prefix_than_DDD_ErrorPrefix_is_reported()
    {
        var result = RunWithPrefix(
            "harbor",
            "[assembly: Module(\"Billing\")]",
            """
            [ErrorCode("billing.account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveDiagnostic("DDD00128", "AccountNotFound").GetMessage().Should().Contain("'harbor.'");
    }

    [Fact]
    public void ErrorPrefix_on_the_module_wins_over_DDD_ErrorPrefix()
    {
        var result = RunWithPrefix(
            "harbor",
            "[assembly: Module(\"Billing\", ErrorPrefix = \"invoicing\")]",
            """
            [ErrorCode("account-not-found", "There is no account {Account}.")]
            public sealed partial record AccountNotFound(string Account) : NotFoundError;
            """);

        result.ShouldHaveExactlyDiagnostics();
        result.Source("AccountNotFound").Should().Contain("Code => \"invoicing.account-not-found\"");
    }

    [Fact]
    public void Without_DDD_ErrorPrefix_no_prefix_goes_into_the_assembly()
    {
        var result = RunIn("[assembly: Module(\"Billing\")]", "public sealed class Nothing;");

        result.HintNames.Should().NotContain("DDDToolkitErrorPrefix");
    }
}
