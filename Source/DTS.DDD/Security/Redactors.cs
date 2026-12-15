using DTS.DDD.Abstractions.Attributes;
using Microsoft.Extensions.Compliance.Classification;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Compliance.Redaction;

namespace DTS.DDD.Security;

/// <summary>
/// Registers the redactors of <c>[Secret]</c>, <c>[Mask]</c> and <c>[MaskEmail]</c> on the redaction builder:
/// <code>
/// builder.Logging.EnableRedaction();
/// builder.Services.AddRedaction(redaction => redaction.SetDDDToolkitRedactors());
/// </code>
/// <para>
/// A source-generated <c>[LoggerMessage]</c> with <c>[LogProperties]</c> then writes the same text as
/// <c>ToString()</c> of a record. <c>[Secret]</c> writes <c>***</c>, <c>[Mask]</c> writes the first characters and
/// <c>***</c>, and <c>[MaskEmail]</c> writes <c>a***@harborworks.test</c>. <c>EnableRedaction()</c> comes from
/// the package Microsoft.Extensions.Telemetry. Without it, the logger writes <c>&lt;omitted&gt;</c> for each classified
/// property.
/// </para>
/// </summary>
public static class DDDToolkitRedactionBuilderExtensions
{
    /// <summary>
    /// Sets <see cref="SecretRedactor"/> for <see cref="SecretAttribute.SecretClassification"/>,
    /// <see cref="MaskRedactor"/> for <see cref="MaskAttribute.MaskedClassification"/> and
    /// <see cref="EmailMaskRedactor"/> for <see cref="MaskEmailAttribute.MaskedEmailClassification"/>.
    /// </summary>
    /// <param name="builder">The builder of <c>AddRedaction</c>.</param>
    /// <param name="keep">
    /// The number of characters that <see cref="MaskRedactor"/> shows, 3 by default. The logging generator passes the
    /// classification of <c>new MaskAttribute()</c>, so the number of <c>[Mask(n)]</c> counts for <c>ToString()</c> only.
    /// </param>
    public static IRedactionBuilder SetDDDToolkitRedactors(this IRedactionBuilder builder, int keep = 3)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.Configure<MaskRedactorOptions>(options => options.Keep = keep);
        return builder
            .SetRedactor<SecretRedactor>(new DataClassificationSet(SecretAttribute.SecretClassification))
            .SetRedactor<MaskRedactor>(new DataClassificationSet(MaskAttribute.MaskedClassification))
            .SetRedactor<EmailMaskRedactor>(new DataClassificationSet(MaskEmailAttribute.MaskedEmailClassification));
    }
}

/// <summary>Writes <c>***</c> for every value, as <c>ToString()</c> of a record does for a <c>[Secret]</c> member.</summary>
public sealed class SecretRedactor : Redactor
{
    private const string Stars = "***";

    /// <inheritdoc />
    public override int GetRedactedLength(ReadOnlySpan<char> input) => Stars.Length;

    /// <inheritdoc />
    public override int Redact(ReadOnlySpan<char> source, Span<char> destination)
    {
        Stars.AsSpan().CopyTo(destination);
        return Stars.Length;
    }
}

/// <summary>The number of characters that <see cref="MaskRedactor"/> shows.</summary>
public sealed class MaskRedactorOptions
{
    /// <summary>The number of characters to show, 3 by default. A value below 0 counts as 0.</summary>
    public int Keep { get; set; } = 3;
}

/// <summary>Writes <see cref="Masking.Start"/> of the value, with <see cref="MaskRedactorOptions.Keep"/> characters.</summary>
/// <param name="options">The options that <c>SetDDDToolkitRedactors</c> configures.</param>
public sealed class MaskRedactor(IOptions<MaskRedactorOptions> options) : Redactor
{
    /// <summary>The number of characters that the redactor shows.</summary>
    public int Keep { get; } = Math.Max(0, options.Value.Keep);

    /// <inheritdoc />
    public override int GetRedactedLength(ReadOnlySpan<char> input) => Masking.Start(Discriminator.Remove(input), Keep)!.Length;

    /// <inheritdoc />
    public override int Redact(ReadOnlySpan<char> source, Span<char> destination)
    {
        var masked = Masking.Start(Discriminator.Remove(source), Keep)!;
        masked.AsSpan().CopyTo(destination);
        return masked.Length;
    }
}

/// <summary>Writes <see cref="Masking.Email"/> of the value: <c>a***@harborworks.test</c>.</summary>
public sealed class EmailMaskRedactor : Redactor
{
    /// <inheritdoc />
    public override int GetRedactedLength(ReadOnlySpan<char> input) => Masking.Email(Discriminator.Remove(input))!.Length;

    /// <inheritdoc />
    public override int Redact(ReadOnlySpan<char> source, Span<char> destination)
    {
        var masked = Masking.Email(Discriminator.Remove(source))!;
        masked.AsSpan().CopyTo(destination);
        return masked.Length;
    }
}

/// <summary>
/// The logger of <c>EnableRedaction()</c> appends <c>:</c> and the tag name to each value before it calls the redactor,
/// for example <c>rhea@harborworks.test:command.Email</c>. <c>LoggerRedactionOptions.ApplyDiscriminator</c> turns this on,
/// and it is on by default. The masks read the part before the last <c>:</c>, so the tag name does not show and a short
/// value does not show in full. A value with a <c>:</c> of its own then shows fewer characters.
/// </summary>
internal static class Discriminator
{
    public static string Remove(ReadOnlySpan<char> source)
    {
        var colon = source.LastIndexOf(':');
        return (colon < 0 ? source : source[..colon]).ToString();
    }
}
