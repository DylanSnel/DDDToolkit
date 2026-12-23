namespace DTS.DDD.Abstractions.Access;

/// <summary>
/// The answer to a set-shaped question only the database can answer, such as the ids of the tickets the
/// caller watches. A row access rule asks whether a value is in it:
/// <code>
/// public static bool Allows(Ticket ticket, IRowUser user) =&gt; user.TicketsIWatch().Contains(ticket.Id);
/// </code>
/// The generator writes that as <c>"Id" = ANY (ARRAY(SELECT "desk".tickets_i_watch()))</c>, which Postgres
/// answers once per statement, before it reads the table, and with the column's index. A rule that asks whether the
/// set holds a value at all uses <see cref="Any"/>.
/// </summary>
/// <remarks>
/// A set is never made in C#: the question that would answer it, an <c>[AccessSet]</c> method, the
/// <c>Ids</c> of a set-shaped access function or one of <see cref="ResourceQuestions"/>, throws
/// <see cref="DatabaseOnlyException"/> when it is called. Ask the database instead, by loading the rows through a
/// context that runs as the caller.
/// </remarks>
/// <typeparam name="T">What the set holds, usually an aggregate's id.</typeparam>
public readonly struct AccessSet<T>
{
    /// <summary>Whether the set holds <paramref name="value"/>, which only the database answers.</summary>
    /// <param name="value">The value to look for, typically a column of the row the rule is about.</param>
    /// <returns>Never: only the database can answer it.</returns>
    /// <exception cref="DatabaseOnlyException">Always.</exception>
    public bool Contains(T value) => throw new DatabaseOnlyException("AccessSet<" + typeof(T).Name + ">.Contains(" + value + ")");

    /// <summary>
    /// Whether the set holds a value, which only the database answers. A rule asks it for access that does not depend on
    /// the row, such as reading the price list with a permission on at least one project:
    /// <code>
    /// public static bool Allows(Price price, IRowUser user) =&gt; user.Holds&lt;ProjectId&gt;("prices.read").Any();
    /// </code>
    /// The generator writes <c>EXISTS (SELECT 1 FROM ...)</c>, which Postgres answers once per statement.
    /// </summary>
    /// <returns>Never: only the database can answer it.</returns>
    /// <exception cref="DatabaseOnlyException">Always.</exception>
    public bool Any() => throw new DatabaseOnlyException("AccessSet<" + typeof(T).Name + ">.Any()");
}
