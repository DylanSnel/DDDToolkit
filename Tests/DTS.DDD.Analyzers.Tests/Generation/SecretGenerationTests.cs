namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// A <c>partial record</c> with a member marked <c>[Secret]</c> gets <c>PrintMembers</c> from the generator. Its
/// <c>ToString()</c> prints <c>***</c> for the marked member and prints every other member as the compiler does.
/// </summary>
public class SecretGenerationTests
{
    private const string Preamble = "using DTS.DDD.Abstractions.Attributes;\n\nnamespace Shop;\n\n";

    private static GeneratorRunOutcome Run(string source) => GeneratorTestHost.Create(Preamble + source).RunCore();

    [Fact]
    public void A_positional_parameter_prints_three_stars()
    {
        var result = Run("public sealed partial record AcceptInvitation([Secret] string Token, string Source);");

        result.ShouldCompile();
        var command = result.Emit().New("Shop.AcceptInvitation", "abc-token", "mail");

        command.ToString().Should().Be("AcceptInvitation { Token = ***, Source = mail }");
    }

    [Fact]
    public void Every_other_member_prints_as_the_compiler_prints_it()
    {
        // Two records with the same members. The compiler writes PrintMembers of Plain, the generator that of Marked.
        const string Members =
            """
            {
                public string Field = "field";
                public static string Static = "static";
                public string Init { get; init; } = "init";
                public string PrivateGet { private get; init; } = "private-get";
                public int this[int index] => index;
                public int? Missing { get; init; }
                public string? Null { get; init; }
                internal string Internal { get; init; } = "internal";
                public System.DateOnly Day { get; init; } = new(2026, 12, 15);
            }
            """;
        var result = Run(
            "public partial record Marked([Secret] string Token, int Count)\n" + Members + "\n"
            + "public record Plain(string Token, int Count)\n" + Members);

        result.ShouldCompile();
        var assembly = result.Emit();
        var marked = assembly.New("Shop.Marked", "abc-token", 3).ToString();
        var plain = assembly.New("Shop.Plain", "abc-token", 3).ToString();

        marked.Should().Be(plain!.Replace("Plain", "Marked").Replace("abc-token", "***"));
    }

    [Fact]
    public void A_property_target_and_a_field_print_three_stars()
    {
        var result = Run(
            """
            public sealed partial record Link([property: Secret] string Url, string Label)
            {
                [Secret] public string Code = "1234";
                [Secret] public string Password { get; init; } = "hunter2";
            }
            """);

        result.ShouldCompile();
        var link = result.Emit().New("Shop.Link", "https://example.test/#invite=abc", "Join");

        link.ToString().Should().Be("Link { Url = ***, Label = Join, Code = ***, Password = *** }");
    }

    [Fact]
    public void A_derived_record_prints_the_members_of_its_base_first()
    {
        var result = Run(
            """
            public abstract record Request(string Tenant);
            public sealed partial record Decline([Secret] string Token) : Request("harbor-works");
            public partial record Secured([Secret] string Key);
            public sealed record Rotated(string Reason) : Secured("old-key");
            """);

        result.ShouldCompile();
        var assembly = result.Emit();

        assembly.New("Shop.Decline", "abc-token").ToString().Should().Be("Decline { Tenant = harbor-works, Token = *** }");
        assembly.New("Shop.Rotated", "expired").ToString().Should().Be("Rotated { Key = ***, Reason = expired }");
    }

    [Fact]
    public void A_record_struct_prints_three_stars()
    {
        var result = Run("public readonly partial record struct Key([Secret] string Value, int Version);");

        result.ShouldCompile();
        var key = result.Emit().New("Shop.Key", "abc", 2);

        key.ToString().Should().Be("Key { Value = ***, Version = 2 }");
    }

    [Fact]
    public void A_generic_record_and_a_nested_record_print_three_stars()
    {
        var result = Run(
            """
            public sealed partial record Envelope<T>([Secret] string Signature, T Body);
            public static partial class Commands
            {
                public sealed partial record Reset([Secret] string Token);
            }
            """);

        result.ShouldCompile();
        var assembly = result.Emit();
        var envelope = Activator.CreateInstance(assembly.Type("Shop.Envelope`1").MakeGenericType(typeof(int)), "sig", 7);

        envelope!.ToString().Should().Be("Envelope { Signature = ***, Body = 7 }");
        assembly.New("Shop.Commands+Reset", "abc").ToString().Should().Be("Reset { Token = *** }");
    }

    [Fact]
    public void A_record_that_declares_ToString_or_PrintMembers_gets_nothing()
    {
        var result = Run(
            """
            public sealed partial record Named([Secret] string Token)
            {
                public override string ToString() => nameof(Named);
            }
            public sealed record Printed([Secret] string Token)
            {
                private bool PrintMembers(System.Text.StringBuilder builder) => false;
            }
            """);

        result.ShouldCompile().ShouldNotHaveGeneratedFor("Named").ShouldNotHaveGeneratedFor("Printed");
        result.Emit().New("Shop.Named", "abc").ToString().Should().Be("Named");
    }

    [Fact]
    public void A_class_and_a_member_that_is_not_printed_get_nothing()
    {
        var result = Run(
            """
            public sealed class Settings
            {
                [Secret] public string ApiKey { get; init; } = "key";
            }
            public sealed record Hidden(string Name)
            {
                [Secret] private string Key { get; init; } = "key";
            }
            """);

        result.ShouldCompile().ShouldHaveExactlyDiagnostics();
        result.ShouldNotHaveGeneratedFor("Settings").ShouldNotHaveGeneratedFor("Hidden");
    }

    [Fact]
    public void A_record_that_is_not_partial_gets_DDD00005()
    {
        var result = Run("public sealed record Reset([Secret] string Token, [Secret] string Code);");

        result.ShouldHaveDiagnostic("DDD00005", at: "Reset");
        result.Count("DDD00005").Should().Be(1, "the record is reported once, whatever the number of marked members");
        result.ShouldNotHaveGeneratedFor("Reset");
    }
}
