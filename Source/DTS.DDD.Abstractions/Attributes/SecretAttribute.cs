using Microsoft.Extensions.Compliance.Classification;

namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Marks a property, a field, a positional parameter or a type of a record member whose value must not appear in a log, such as a
/// bearer token or the link that carries one.
/// <code>
/// public sealed partial record AcceptInvitationCommand([Secret] string Token) : IResultCommand&lt;Seat&gt;;
/// </code>
/// <para>
/// In a <c>partial record</c>, the generator writes <c>PrintMembers</c>, so <c>ToString()</c> prints
/// <c>AcceptInvitationCommand { Token = *** }</c>. The other members print as the compiler prints them. A record that
/// declares <c>ToString</c> or <c>PrintMembers</c> itself gets nothing generated. A record that is not <c>partial</c>
/// gets the diagnostic DDD00005.
/// </para>
/// <para>
/// The attribute derives from <see cref="DataClassificationAttribute"/> with the classification
/// <see cref="SecretClassification"/>. A source-generated <c>[LoggerMessage]</c> with <c>[LogProperties]</c> reads each
/// property of the object on its own. For a property with this attribute it writes <c>&lt;omitted&gt;</c>, or the
/// output of the redactor that <c>AddRedaction</c> configures for the classification.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, Inherited = true)]
public sealed class SecretAttribute : DataClassificationAttribute
{
    /// <summary>The classification <c>DTS:Secret</c>, for <c>AddRedaction</c> and <c>SetRedactor</c>.</summary>
    public static DataClassification SecretClassification { get; } = new("DTS", "Secret");

    /// <summary>Marks the member with <see cref="SecretClassification"/>.</summary>
    public SecretAttribute()
        : base(SecretClassification)
    {
    }
}
