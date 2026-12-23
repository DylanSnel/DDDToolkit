namespace DTS.DDD.Invariants;

/// <summary>
/// One named rule that must hold for <typeparamref name="TEntity"/>.
/// <para>
/// Write these as nested types of the entity they are about, each in its own file under an
/// <c>Invariants</c> folder:
/// </para>
/// <code>
/// // Ordering/Invariants/MustHaveLines.cs
/// public partial class Order
/// {
///     public sealed class MustHaveLines : IInvariant&lt;Order&gt;
///     {
///         // ...
///     }
/// }
/// </code>
/// <para>
/// Nesting is not a style preference. A nested type can read the enclosing type's private state, so
/// a rule about <c>_lines</c> does not force <c>_lines</c> to become public; and the generator
/// already holds the entity's symbol, so it finds these without scanning the compilation. An
/// implementation that is not nested inside the entity it is about is reported by
/// <c>DTS.DDD.Analyzers</c> rather than silently never running.
/// </para>
/// <para>
/// Implementations must be stateless and have an accessible parameterless constructor: the generator
/// creates one instance per entity type and reuses it for every check.
/// </para>
/// </summary>
/// <typeparam name="TEntity">The entity or aggregate this rule is about.</typeparam>
public interface IInvariant<in TEntity>
{
    /// <summary>
    /// A stable machine-readable identifier for this rule. A caller can branch on the code without matching on the message, so
    /// the message is no part of your API. <c>DTS.DDD.Analyzers</c> reads the code to report two rules on one entity that
    /// share a code.
    /// </summary>
    string Code { get; }

    /// <summary>
    /// Runs the rule. <c>Check</c> returns <see langword="null"/> when the rule holds. Otherwise <c>Check</c> returns an
    /// <see cref="InvariantFailure"/> that says what is wrong and can name the values that broke the rule. A string converts to
    /// <see cref="InvariantFailure"/>. A rule that names values adds the values with <see cref="InvariantFailure.With"/>, so the
    /// message can be translated.
    /// <para>
    /// <c>Check</c> returns no <see cref="InvariantViolation"/>, because <c>Check</c> runs for every changed entity on every
    /// save. When the rule holds, <c>Check</c> returns <see langword="null"/> and allocates nothing. The caller pairs the
    /// failure with <see cref="Code"/>, so the code is written in one place.
    /// </para>
    /// </summary>
    /// <param name="entity">The object to check. Never <see langword="null"/>.</param>
    InvariantFailure? Check(TEntity entity);
}
