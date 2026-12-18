namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Sets the prefix of the error codes of an assembly that is no module, such as a package:
/// <code>
/// [assembly: ErrorCodePrefix("Tenancy")]
///
/// [ErrorCode("Seat.Suspended", "Your seat in this tenant has been suspended.")]   // code: Tenancy.Seat.Suspended
/// public sealed partial record SeatSuspended : NotPermittedError;
/// </code>
/// <para>
/// A module has a prefix already: the module's name, or <see cref="ModuleAttribute.ErrorPrefix"/>. The
/// generic errors of <c>DTS.DDD.Results</c>, such as <c>NotFound&lt;T&gt;</c>, read this attribute from the assembly
/// of <c>T</c>.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class ErrorCodePrefixAttribute : Attribute
{
    /// <param name="prefix">The prefix, such as <c>Tenancy</c>.</param>
    /// <exception cref="ArgumentException">The prefix is empty or white space.</exception>
    public ErrorCodePrefixAttribute(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new ArgumentException("An error code prefix cannot be empty.", nameof(prefix));
        }

        Prefix = prefix;
    }

    /// <summary>The prefix, such as <c>Tenancy</c>.</summary>
    public string Prefix { get; }
}
