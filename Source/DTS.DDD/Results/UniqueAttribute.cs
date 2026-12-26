using DTS.DDD.Abstractions.Attributes;

namespace DTS.DDD.Results;

/// <summary>
/// The value of the property occurs once among the rows with the same values in <see cref="Within"/>. A save that stores
/// the value a second time is refused with <c>Duplicate&lt;T&gt;</c> of the class, also when two commands pass a check in
/// C# at the same moment:
/// <code>
/// [AggregateRoot&lt;BerthId&gt;]
/// public sealed partial class Berth
/// {
///     public HarborId HarborId { get; private set; }
///
///     // One berth 7 per harbor. The second one is refused with Harbors.Berth.Duplicate.
///     [Unique(nameof(HarborId))]
///     public int Number { get; private set; }
/// }
/// </code>
/// <para>
/// <c>AddDDDToolkitConventions()</c> of DTS.DDD.EntityFramework makes a unique index over <see cref="Within"/> and the
/// property, in that order. On a child entity the foreign key to the owner comes first, so the value occurs once per
/// owner. <see cref="UniqueAttribute{TError}"/> refuses with an error of the application.
/// </para>
/// <para>
/// An index with a filter, and an index over a shadow property, stay in <c>OnModelCreating</c> with <c>HasIndex</c>.
/// </para>
/// </summary>
/// <param name="within">The other properties of the class that the index covers, such as the tenant. Empty for a value that occurs once in the table, or once per owner on a child entity.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
[ModelConvention("DTS.DDD.EntityFramework.Conventions.UniqueConvention, DTS.DDD.EntityFramework")]
public class UniqueAttribute(params string[] within) : Attribute
{
    /// <summary>The other properties that the index covers, in the order of the index.</summary>
    public IReadOnlyList<string> Within { get; } = within ?? [];

    /// <summary>
    /// Whether two rows without a value count as equal, so only one row may have no value. The default is <see langword="false"/>.
    /// Postgres 15 or later has this as <c>NULLS NOT DISTINCT</c>. Another provider ignores the setting.
    /// </summary>
    public bool NullsAreEqual { get; init; }

    /// <summary>The error that refuses a second row of <paramref name="type"/> with the same value.</summary>
    /// <param name="type">The class that has the property.</param>
    public virtual Error ErrorFor(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return (Error)Activator.CreateInstance(typeof(Duplicate<>).MakeGenericType(type), [null])!;
    }
}

/// <summary>
/// <see cref="UniqueAttribute"/> with the error that refuses a second row with the same value:
/// <code>
/// [ErrorCode("Berth.Number-Taken", "Another berth of this harbor has this number.", Field = "number")]
/// public sealed partial record NumberTaken : ConflictError;
///
/// [Unique&lt;NumberTaken&gt;(nameof(HarborId))]
/// public int Number { get; private set; }
/// </code>
/// The refusal has the code, the message, the kind and <see cref="Error.Field"/> of <typeparamref name="TError"/>.
/// </summary>
/// <typeparam name="TError">The error, which has a constructor without parameters.</typeparam>
/// <param name="within">The other properties of the class that the index covers, such as the tenant.</param>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
[ModelConvention("DTS.DDD.EntityFramework.Conventions.UniqueConvention, DTS.DDD.EntityFramework")]
public sealed class UniqueAttribute<TError>(params string[] within) : UniqueAttribute(within)
    where TError : Error, new()
{
    /// <inheritdoc />
    public override Error ErrorFor(Type type) => new TError();
}
