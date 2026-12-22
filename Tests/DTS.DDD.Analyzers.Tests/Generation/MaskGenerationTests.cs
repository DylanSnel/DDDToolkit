namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// A <c>partial record</c> with a member marked <c>[Mask]</c> gets <c>PrintMembers</c> from the generator. Its
/// <c>ToString()</c> prints the form of <c>Masking</c> for the marked member: <c>[Mask(3)]</c> prints <c>Ada***</c>
/// and <c>[MaskEmail]</c> prints <c>a***@harborworks.test</c>.
/// </summary>
public class MaskGenerationTests
{
    private const string Preamble = "using DTS.DDD.Abstractions.Attributes;\n\nnamespace Shop;\n\n";

    private static GeneratorRunOutcome Run(string source) => GeneratorTestHost.Create(Preamble + source).RunCore();

    [Fact]
    public void A_number_keeps_that_many_characters_and_an_email_keeps_the_domain()
    {
        var result = Run("public sealed partial record InviteSeat([MaskEmail] string Email, [Mask(4)] string Name, string Role);");

        result.ShouldCompile();
        var command = result.Emit().New("Shop.InviteSeat", "rhea@harborworks.test", "Rhea Harbor", "admin");

        command.ToString().Should().Be("InviteSeat { Email = r***@harborworks.test, Name = Rhea***, Role = admin }");
    }

    [Fact]
    public void Mask_without_a_number_keeps_three_characters()
    {
        var result = Run("public sealed partial record Rename([Mask] string Name);");

        result.ShouldCompile();

        result.Emit().New("Shop.Rename", "Harbor Works").ToString().Should().Be("Rename { Name = Har*** }");
    }

    [Fact]
    public void A_short_value_never_shows_in_full_and_null_prints_as_the_compiler_prints_it()
    {
        var result = Run("public sealed partial record Rename([Mask(3)] string? Name, [MaskEmail] string? Email);");

        result.ShouldCompile();
        var assembly = result.Emit();

        assembly.New("Shop.Rename", "Leo", null).ToString().Should().Be("Rename { Name = Le***, Email =  }");
    }

    [Fact]
    public void A_value_that_is_no_string_is_masked_by_its_ToString()
    {
        var result = Run("public sealed partial record Call([Mask(2)] int Pin, [property: Mask(1)] System.Guid Id);");

        result.ShouldCompile();
        var call = result.Emit().New("Shop.Call", 4321, System.Guid.Parse("a1b2c3d4-0000-0000-0000-000000000000"));

        call.ToString().Should().Be("Call { Pin = 43***, Id = a*** }");
    }

    [Fact]
    public void A_single_value_object_is_masked_by_its_value()
    {
        var result = Run(
            """
            [SingleValueObject<string>]
            public partial record EmailAddress;

            [SingleValueObject<string>]
            public partial record PersonName;

            public sealed partial record Invite([MaskEmail] EmailAddress Email, [Mask(2)] PersonName Name, [MaskEmail] EmailAddress? Backup, [Mask] PersonName? Nickname);

            public static class Print
            {
                public static string Full() => new Invite("rhea@harborworks.test", "Rhea Harbor", "ada@harborworks.test", "Rheaster").ToString();

                public static string Empty() => new Invite("rhea@harborworks.test", "Rhea Harbor", null, null).ToString();
            }
            """);

        result.ShouldCompile();
        var assembly = result.Emit();

        assembly.CallStatic("Shop.Print", "Full").Should().Be(
            "Invite { Email = r***@harborworks.test, Name = Rh***, Backup = a***@harborworks.test, Nickname = Rhe*** }");
        assembly.CallStatic("Shop.Print", "Empty").Should().Be("Invite { Email = r***@harborworks.test, Name = Rh***, Backup = , Nickname =  }");
    }

    [Fact]
    public void A_member_whose_type_is_marked_is_masked_without_an_attribute_of_its_own()
    {
        var result = Run(
            """
            [MaskEmail]
            [SingleValueObject<string>]
            public partial record EmailAddress;

            [Secret]
            [SingleValueObject<string>]
            public partial record InvitationToken;

            public sealed partial record Me(EmailAddress? Email, InvitationToken Token, [Mask(2)] EmailAddress Backup);

            public static class Print
            {
                public static string Full() => new Me("rhea@harborworks.test", "abc-token", "ada@harborworks.test").ToString();

                public static string Empty() => new Me(null, "abc-token", "ada@harborworks.test").ToString();

                public static string Plain() => ((EmailAddress)"rhea@harborworks.test").Value;
            }
            """);

        result.ShouldCompile();
        var assembly = result.Emit();

        assembly.CallStatic("Shop.Print", "Full").Should().Be("Me { Email = r***@harborworks.test, Token = ***, Backup = ad*** }");
        assembly.CallStatic("Shop.Print", "Empty").Should().Be("Me { Email = , Token = ***, Backup = ad*** }");
        assembly.CallStatic("Shop.Print", "Plain").Should().Be("rhea@harborworks.test");
    }

    [Fact]
    public void A_record_with_a_member_of_a_marked_type_that_is_not_partial_gets_DDD00005()
    {
        var result = Run(
            """
            [MaskEmail]
            [SingleValueObject<string>]
            public partial record EmailAddress;

            public sealed record Me(EmailAddress Email);
            """);

        result.ShouldHaveDiagnostic("DDD00005", at: "Me");
    }

    [Fact]
    public void A_value_object_with_a_member_of_a_marked_type_overrides_PrintMembers_of_its_base()
    {
        var result = Run(
            """
            [MaskEmail]
            [SingleValueObject<string>]
            public partial record EmailAddress;

            [ValueObject]
            public partial record Profile
            {
                public Profile(EmailAddress email, string name) => (Email, Name) = (email, name);

                public EmailAddress Email { get; protected init; }

                [Mask(2)] public string Name { get; protected init; }
            }

            public static class Print
            {
                public static string Full() => new Profile("rhea@harborworks.test", "Rhea Harbor").ToString();
            }
            """);

        result.ShouldCompile();
        result.Emit().CallStatic("Shop.Print", "Full").Should().Be("Profile { Email = r***@harborworks.test, Name = Rh*** }");
    }

    [Fact]
    public void Secret_and_the_masks_mix_and_Secret_wins_on_one_member()
    {
        var result = Run(
            """
            public sealed partial record Accept([Secret] string Token, [MaskEmail] string Email)
            {
                [Secret, Mask(3)] public string Code { get; init; } = "1234";
                [Mask(2)] public string Phone = "0612345678";
                [MaskEmail, Mask(3)] public string Backup { get; init; } = "leo@harborworks.test";
            }
            """);

        result.ShouldCompile();
        var accept = result.Emit().New("Shop.Accept", "abc-token", "tove@harborworks.test");

        accept.ToString().Should().Be("Accept { Token = ***, Email = t***@harborworks.test, Code = ***, Phone = 06***, Backup = l***@harborworks.test }");
    }

    [Fact]
    public void A_record_that_is_not_partial_gets_DDD00005_once()
    {
        var result = Run(
            """
            public sealed record Invite([MaskEmail] string Email, [Mask(3)] string Name);
            public sealed record Accept([Secret] string Token, [MaskEmail] string Email);
            """);

        result.ShouldHaveDiagnostic("DDD00005", at: "Invite");
        result.ShouldHaveDiagnostic("DDD00005", at: "Accept");
        result.Count("DDD00005").Should().Be(2, "each record is reported once, whatever the number and kind of marked members");
        result.ShouldNotHaveGeneratedFor("Invite").ShouldNotHaveGeneratedFor("Accept");
    }
}
