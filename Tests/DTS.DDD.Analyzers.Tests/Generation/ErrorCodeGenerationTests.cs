using DTS.DDD.Results;

namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// An error record with <c>[ErrorCode]</c> gets <c>Code</c>, <c>Message</c> and <c>Arguments</c> from the generator.
/// <c>Message</c> fills the placeholders from the properties with the invariant culture, and <c>Arguments</c> holds the
/// public properties of the record and of its bases below <c>Error</c>. The project sets
/// <c>[assembly: ErrorCodePrefix("Shop")]</c>, so <c>Stock.OutOfStock</c> becomes <c>Shop.Stock.OutOfStock</c>.
/// </summary>
public class ErrorCodeGenerationTests
{
    private const string Preamble = "using DTS.DDD.Abstractions.Attributes;\nusing DTS.DDD.Results;\n\n[assembly: ErrorCodePrefix(\"Shop\")]\n\nnamespace Shop;\n\n";

    private static GeneratorRunOutcome Run(string source) => GeneratorTestHost.Create(Preamble + source).RunCore();

    [Fact]
    public void A_record_gets_its_code_message_and_arguments()
    {
        var result = Run(
            """
            [ErrorCode("Stock.OutOfStock", "Only {Available} left of {Sku}.")]
            public sealed partial record OutOfStock(string Sku, int Available) : ConflictError;
            """);

        result.ShouldCompile();
        var error = (Error)result.Emit().New("Shop.OutOfStock", "tea", 5);

        error.Should().BeAssignableTo<ConflictError>();
        error.Code.Should().Be("Shop.Stock.OutOfStock");
        error.Message.Should().Be("Only 5 left of tea.");
        error.Arguments.Should().BeEquivalentTo(new Dictionary<string, object?> { ["Sku"] = "tea", ["Available"] = 5 });
        error.Arguments["available"].Should().Be(5, "the arguments of an error are matched without regard to case");
    }

    [Fact]
    public void The_message_uses_the_invariant_culture_and_a_format_of_the_placeholder()
    {
        var result = Run(
            """
            [ErrorCode("Price.TooLow", "The price {Price:0.00} is below {Minimum}.")]
            public sealed partial record PriceTooLow(decimal Price, decimal Minimum) : InvalidError;
            """);

        result.ShouldCompile();
        var previous = Thread.CurrentThread.CurrentCulture;
        try
        {
            Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("nl-NL");
            var error = (Error)result.Emit().New("Shop.PriceTooLow", 1.5m, 2.25m);

            error.Message.Should().Be("The price 1.50 is below 2.25.");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    [Fact]
    public void A_placeholder_of_a_single_value_object_prints_its_value()
    {
        var result = Run(
            """
            [SingleValueObject<string>]
            public partial record EmailAddress;

            [ErrorCode("Owner.HasAccount", "{Email} has an account. {Email,-5}|")]
            public sealed partial record OwnerHasAccount(EmailAddress Email) : ConflictError;

            public static class Make
            {
                public static Error Owner() => new OwnerHasAccount("rhea@harborworks.test");
            }
            """);

        result.ShouldCompile();
        var error = (Error)result.Emit().CallStatic("Shop.Make", "Owner")!;

        error.Message.Should().Be("rhea@harborworks.test has an account. rhea@harborworks.test|");
    }

    [Fact]
    public void Doubled_braces_are_literal_braces()
    {
        var result = Run(
            """
            [ErrorCode("Template.Broken", "The template {{name}} misses {Name}.")]
            public sealed partial record TemplateBroken(string Name) : InvalidError;
            """);

        result.ShouldCompile();
        var error = (Error)result.Emit().New("Shop.TemplateBroken", "title");

        error.Message.Should().Be("The template {name} misses title.");
    }

    [Fact]
    public void The_field_of_the_attribute_is_the_argument_Field()
    {
        var result = Run(
            """
            [ErrorCode("Price.TooLow", "The price is below {Minimum}.", Field = "price")]
            public sealed partial record PriceTooLow(decimal Minimum) : InvalidError;

            [ErrorCode("Price.Missing", "Enter a price.", Field = "price")]
            public sealed partial record PriceMissing() : InvalidError;
            """);

        result.ShouldCompile();
        var tooLow = (Error)result.Emit().New("Shop.PriceTooLow", 2.25m);
        var missing = (Error)result.Emit().New("Shop.PriceMissing");

        tooLow.Field.Should().Be("price");
        tooLow.Arguments.Should().BeEquivalentTo(new Dictionary<string, object?> { ["Field"] = "price", ["Minimum"] = 2.25m });
        missing.Field.Should().Be("price");
    }

    [Fact]
    public void A_record_without_properties_has_no_arguments()
    {
        var result = Run(
            """
            [ErrorCode("Basket.Empty", "The basket is empty.")]
            public sealed partial record BasketEmpty() : ConflictError;
            """);

        result.ShouldCompile();
        var error = (Error)result.Emit().New("Shop.BasketEmpty");

        error.Message.Should().Be("The basket is empty.");
        error.Arguments.Should().BeEmpty();
    }

    [Fact]
    public void Two_errors_with_the_same_values_are_equal()
    {
        var result = Run(
            """
            [ErrorCode("Stock.Unknown", "There is no stock with SKU {Sku}.")]
            public sealed partial record StockUnknown(string Sku) : NotFoundError;
            """);

        result.ShouldCompile();
        var emitted = result.Emit();

        emitted.New("Shop.StockUnknown", "tea").Should().Be(emitted.New("Shop.StockUnknown", "tea"));
        emitted.New("Shop.StockUnknown", "tea").Should().NotBe(emitted.New("Shop.StockUnknown", "coffee"));
    }

    [Fact]
    public void A_property_of_a_base_record_is_an_argument_and_a_placeholder()
    {
        var result = Run(
            """
            public abstract record StockError(string Sku) : ConflictError;

            [ErrorCode("Stock.Blocked", "Stock {Sku} is blocked until {Until}.")]
            public sealed partial record StockBlocked(string Sku, string Until) : StockError(Sku);
            """);

        result.ShouldCompile();
        var error = (Error)result.Emit().New("Shop.StockBlocked", "tea", "Monday");

        error.Message.Should().Be("Stock tea is blocked until Monday.");
        error.Arguments.Keys.Should().BeEquivalentTo("Sku", "Until");
    }

    [Fact]
    public void Failures_of_an_invalid_error_are_no_argument()
    {
        var result = Run(
            """
            [ErrorCode("Address.PostalCode-Required", "A postal code is required in {Country}.")]
            public sealed partial record PostalCodeRequired(string Country) : InvalidError;
            """);

        result.ShouldCompile();
        var error = (Error)result.Emit().New("Shop.PostalCodeRequired", "NL");

        error.Arguments.Keys.Should().BeEquivalentTo(["Country"], "Failures belongs to InvalidError, and a client reads it apart from the arguments");
    }
}
