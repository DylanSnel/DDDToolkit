using Microsoft.Extensions.Compliance.Classification;

namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Marks a property, a field, a positional parameter or a type of a record member whose value a log shows only in part: the first
/// characters and then <c>***</c>.
/// <code>
/// public sealed partial record InviteSeatCommand([MaskEmail] string Email, [Mask(4)] string Name);
/// </code>
/// <para>
/// In a <c>partial record</c>, the generator writes <c>PrintMembers</c>, so <c>ToString()</c> prints
/// <c>InviteSeatCommand { Email = r***@harborworks.test, Name = Rhea*** }</c>. <c>[Mask]</c> without a number keeps 3
/// characters. <see cref="Masking.Start"/> writes the form. A record that is not <c>partial</c> gets the diagnostic
/// DDD00005.
/// </para>
/// <para>
/// The attribute derives from <see cref="DataClassificationAttribute"/>, with the classification
/// <see cref="MaskedClassification"/>. A source-generated <c>[LoggerMessage]</c> with <c>[LogProperties]</c> writes
/// <c>&lt;omitted&gt;</c> for the property. With <c>EnableRedaction()</c> on the logging builder and
/// <c>SetDDDToolkitRedactors()</c> of DTS.DDD on the redaction builder, it writes the masked form. The logging generator
/// reads the classification from <c>new MaskAttribute()</c>, so the redactor gets no number. The redactor keeps the number
/// of characters that <c>SetDDDToolkitRedactors</c> sets, 3 by default.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = true)]
public sealed class MaskAttribute : DataClassificationAttribute
{
    /// <summary>The number of characters that <c>[Mask]</c> without a number keeps.</summary>
    public const int DefaultKeep = 3;

    /// <summary>The classification <c>DTS:Masked</c> of <c>[Mask]</c>.</summary>
    public static DataClassification MaskedClassification { get; } = new("DTS", "Masked");

    /// <summary>Shows the first 3 characters of the value and then <c>***</c>.</summary>
    public MaskAttribute()
        : this(DefaultKeep)
    {
    }

    /// <summary>Shows the first <paramref name="keep"/> characters of the value and then <c>***</c>.</summary>
    /// <param name="keep">The number of characters to show. A value below 0 counts as 0.</param>
    public MaskAttribute(int keep)
        : base(MaskedClassification)
    {
        Keep = Math.Max(0, keep);
    }

    /// <summary>The number of characters that <c>ToString()</c> shows.</summary>
    public int Keep { get; }
}

/// <summary>
/// Marks a property, a field, a positional parameter or a type of a record member that holds an e-mail address. A log shows the first
/// character, <c>***</c> and the domain: <c>a***@harborworks.test</c>. <see cref="Masking.Email"/> writes the form.
/// <para>
/// The attribute derives from <see cref="DataClassificationAttribute"/>, with the classification
/// <see cref="MaskedEmailClassification"/>. See <see cref="MaskAttribute"/> for <c>ToString()</c>, <c>[LogProperties]</c>
/// and redaction.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = true)]
public sealed class MaskEmailAttribute : DataClassificationAttribute
{
    /// <summary>The classification <c>DTS:MaskedEmail</c> of <c>[MaskEmail]</c>.</summary>
    public static DataClassification MaskedEmailClassification { get; } = new("DTS", "MaskedEmail");

    /// <summary>Shows the first character, <c>***</c> and the domain.</summary>
    public MaskEmailAttribute()
        : base(MaskedEmailClassification)
    {
    }
}

/// <summary>The masked forms of <see cref="MaskAttribute"/> and <see cref="MaskEmailAttribute"/>, for generated code and for redactors.</summary>
public static class Masking
{
    private const string Stars = "***";

    /// <summary>
    /// The first <paramref name="keep"/> characters of <paramref name="value"/>, then <c>***</c>. A value of
    /// <paramref name="keep"/> characters or fewer shows one character less than it has, so the whole value never shows:
    /// <c>Start("Ada", 3)</c> returns <c>Ad***</c>. <c>null</c> returns <c>null</c>, as the compiler prints it.
    /// </summary>
    public static string? Start(string? value, int keep)
    {
        if (value is null)
        {
            return null;
        }

        var shown = Math.Max(0, Math.Min(keep, value.Length - 1));
        return value.Substring(0, shown) + Stars;
    }

    /// <summary>
    /// The first character of the local part, <c>***</c> and the domain: <c>Email("ada@harborworks.test")</c> returns
    /// <c>a***@harborworks.test</c>. A value without an <c>@</c> after its first character returns
    /// <c>Start(value, 1)</c>. <c>null</c> returns <c>null</c>.
    /// </summary>
    public static string? Email(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var at = value.LastIndexOf('@');
        return at > 0 ? value.Substring(0, 1) + Stars + value.Substring(at) : Start(value, 1);
    }
}
