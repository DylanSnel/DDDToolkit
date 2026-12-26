namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// A code that a value object adds in <c>Validate</c>, such as <c>Harbor.Berth.Name-Invalid</c>, gets
/// <c>[assembly: UsesValidationCode("Harbor.Berth.Name-Invalid", "...")]</c> from the generator, once per code and text.
/// </summary>
public class ValidationCodeGenerationTests
{
    private const string Preamble = "using DTS.DDD.Abstractions.Attributes;\nusing DTS.DDD.Validation;\n\nnamespace Harbor;\n\n";

    private static GeneratorRunOutcome Run(string source) => GeneratorTestHost.Create(Preamble + source).RunCore();

    private static string Attribute(string arguments) => "[assembly: global::DTS.DDD.Results.UsesValidationCodeAttribute(" + arguments + ")]";

    [Fact]
    public void A_code_and_a_text_of_constants_get_one_attribute()
    {
        var result = Run(
            """
            [SingleValueObject<string>]
            public partial record BerthName
            {
                public const string InvalidCode = "Harbor.Berth.Name-Invalid";
                public const int MaxLength = 40;

                protected override void Validate(ValidationErrorBuilder errors)
                {
                    errors.Add("A name has 1 to " + MaxLength + " characters.", nameof(Value), InvalidCode, Value);
                    errors.Add($"A name has 1 to {MaxLength} characters.", code: InvalidCode);
                    errors.Add("A name is a \"name\".", nameof(Value), "Harbor.Berth.Name-Quoted");
                }
            }
            """);

        result.ShouldCompile();
        var source = result.Source("DDDToolkitValidationCodes");
        source.Should().Contain(Attribute("\"Harbor.Berth.Name-Invalid\", \"A name has 1 to 40 characters.\""));
        source.Should().Contain(Attribute("\"Harbor.Berth.Name-Quoted\", \"A name is a \\\"name\\\".\""));
        source.Split("Harbor.Berth.Name-Invalid").Should().HaveCount(2);
    }

    [Fact]
    public void A_code_that_a_helper_builds_from_the_arguments_of_the_call_gets_an_attribute_per_call()
    {
        var result = Run(
            """
            internal static class Text
            {
                public static void Required(ValidationErrorBuilder errors, string value, string property, string code)
                {
                    errors.Add("A value is required.", property, code + "-Required", value);
                    AtMost(errors, value, property, code);
                }

                public static void AtMost(ValidationErrorBuilder errors, string value, string property, string code)
                    => errors.Add("The text is too long.", property, code + "-TooLong", value);
            }

            [SingleValueObject<string>]
            public partial record BerthName
            {
                protected override void Validate(ValidationErrorBuilder errors) => Text.Required(errors, Value, nameof(Value), "Harbor.Berth.Name");
            }

            [SingleValueObject<string>]
            public partial record BerthNote
            {
                protected override void Validate(ValidationErrorBuilder errors) => Text.AtMost(errors, Value, nameof(Value), code: "Harbor.Berth.Note");
            }
            """);

        result.ShouldCompile();
        var source = result.Source("DDDToolkitValidationCodes");
        source.Should().Contain(Attribute("\"Harbor.Berth.Name-Required\", \"A value is required.\""));
        source.Should().Contain(Attribute("\"Harbor.Berth.Name-TooLong\", \"The text is too long.\""));
        source.Should().Contain(Attribute("\"Harbor.Berth.Note-TooLong\", \"The text is too long.\""));
        source.Should().NotContain("Harbor.Berth.Note-Required");
    }

    [Fact]
    public void A_text_that_depends_on_the_value_is_null_and_such_a_code_gets_no_attribute()
    {
        var result = Run(
            """
            [SingleValueObject<string>]
            public partial record BerthName
            {
                protected override void Validate(ValidationErrorBuilder errors)
                {
                    errors.Add("Not a name: " + Value, nameof(Value), "Harbor.Berth.Name-Invalid");
                    errors.Add("Not a name.", nameof(Value), "Harbor." + Value);
                    errors.Add("Not a name.");
                }
            }
            """);

        result.ShouldCompile();
        result.Source("DDDToolkitValidationCodes").Split("[assembly:").Should().HaveCount(2)
            .And.Contain(part => part.Contains("\"Harbor.Berth.Name-Invalid\", null"));
    }
}
