using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Security;
using FluentAssertions;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.Compliance.Redaction;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Tests.Security;

/// <summary>
/// <c>SetDDDToolkitRedactors</c> registers a redactor for each classification of <c>[Secret]</c>, <c>[Mask]</c> and
/// <c>[MaskEmail]</c>.
/// Each redactor writes the same text as <c>ToString()</c> of a record.
/// </summary>
public class RedactorsTests
{
    private static IRedactorProvider Provider(Action<IRedactionBuilder> configure)
        => new ServiceCollection()
            .AddRedaction(configure)
            .BuildServiceProvider()
            .GetRequiredService<IRedactorProvider>();

    private static string Redact(IRedactorProvider provider, DataClassification classification, string value)
        => provider.GetRedactor(new DataClassificationSet(classification)).Redact(value);

    [Fact]
    public void A_secret_redacts_to_three_stars()
    {
        var provider = Provider(redaction => redaction.SetDDDToolkitRedactors());

        Redact(provider, SecretAttribute.SecretClassification, "abc-token").Should().Be("***");
    }

    [Fact]
    public void A_mask_keeps_three_characters_by_default()
    {
        var provider = Provider(redaction => redaction.SetDDDToolkitRedactors());

        Redact(provider, MaskAttribute.MaskedClassification, "Harbor Works").Should().Be("Har***");
    }

    [Fact]
    public void A_mask_keeps_the_number_of_characters_that_the_builder_sets()
    {
        var provider = Provider(redaction => redaction.SetDDDToolkitRedactors(keep: 5));

        Redact(provider, MaskAttribute.MaskedClassification, "Harbor Works").Should().Be("Harbo***");
    }

    [Fact]
    public void An_email_mask_keeps_the_first_character_and_the_domain()
    {
        var provider = Provider(redaction => redaction.SetDDDToolkitRedactors());

        Redact(provider, MaskEmailAttribute.MaskedEmailClassification, "ada@harborworks.test").Should().Be("a***@harborworks.test");
    }

    [Fact]
    public void The_masks_leave_out_the_discriminator_of_the_logger()
    {
        // EnableRedaction() appends ":" and the tag name to the value, LoggerRedactionOptions.ApplyDiscriminator.
        var provider = Provider(redaction => redaction.SetDDDToolkitRedactors());

        Redact(provider, MaskEmailAttribute.MaskedEmailClassification, "rhea@harborworks.test:command.Email")
            .Should().Be("r***@harborworks.test");
        Redact(provider, MaskAttribute.MaskedClassification, "Leo:command.Name").Should().Be("Le***");
    }

    [Theory]
    [InlineData("Ada", 3, "Ad***")]
    [InlineData("Ada Lovelace", 3, "Ada***")]
    [InlineData("A", 3, "***")]
    [InlineData("", 3, "***")]
    [InlineData("Rhea", 0, "***")]
    [InlineData("Rhea", -2, "***")]
    public void Start_never_shows_the_whole_value(string value, int keep, string masked)
        => Masking.Start(value, keep).Should().Be(masked);

    [Theory]
    [InlineData("ada@harborworks.test", "a***@harborworks.test")]
    [InlineData("leo.tove@north.harborworks.test", "l***@north.harborworks.test")]
    [InlineData("@harborworks.test", "@***")]
    [InlineData("no-address", "n***")]
    public void Email_keeps_the_first_character_and_the_domain(string value, string masked)
        => Masking.Email(value).Should().Be(masked);

    [Fact]
    public void Null_stays_null()
    {
        Masking.Start(null, 3).Should().BeNull();
        Masking.Email(null).Should().BeNull();
    }
}
