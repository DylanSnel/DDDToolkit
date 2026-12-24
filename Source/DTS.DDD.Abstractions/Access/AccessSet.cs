namespace DTS.DDD.Abstractions.Access;

/// <summary>
/// The answer to a set-shaped question only the database can answer, such as the ids of the tickets the
/// caller watches. A row access rule asks whether a value is in it:
/// <code>
/// public static bool Allows(Ticket ticket, IRowUser user) =&gt; user.TicketsIWatch().Contains(ticket.Id);
/// </code>
/// The generator writes that as <c>"Id" = ANY (ARRAY(SELECT "desk".tickets_i_watch()))</c>, which Postgres
/// runs once per statement, before it reads the table. Postgres then uses the index of the column. A rule checks with
/// <see cref="Any"/> whether the set holds at least one value.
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
    /// Whether the set holds at least one value. A rule uses <c>Any</c> for access that does not depend on the row. In this example a
    /// caller with a permission on at least one project reads every price:
    /// <code>
    /// public static bool Allows(Price price, IRowUser user) =&gt; user.Holds&lt;ProjectId&gt;("prices.read").Any();
    /// </code>
    /// The generator writes <c>EXISTS (SELECT 1 FROM ...)</c>, which Postgres runs once per statement.
    /// </summary>
    /// <returns>Nothing. The method always throws, because the set exists only in the database.</returns>
    /// <exception cref="DatabaseOnlyException">Always.</exception>
    public bool Any() => throw new DatabaseOnlyException("AccessSet<" + typeof(T).Name + ">.Any()");
}
