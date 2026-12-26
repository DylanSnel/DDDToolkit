namespace DTS.DDD.EntityFramework.Postgres;

public static partial class PostgresRowAccess
{
    private const string RowsStart = "#variable_conflict use_column\nBEGIN\nRETURN QUERY\n";

    private const string RowsEnd = "\n;\nEND";

    private const string ValueStart = "#variable_conflict use_column\nBEGIN\nRETURN (SELECT answer.value FROM (\n";

    private const string ValueEnd = "\n) AS answer(value) LIMIT 1);\nEND";

    /// <summary>
    /// The settings of a function that keeps its plan. <c>plan_cache_mode = force_generic_plan</c> makes PL/pgSQL keep
    /// one plan from the first call. Without the setting PL/pgSQL plans a query with parameters again in each of its
    /// first five calls on a connection, and in every call when Postgres estimates that a plan per value is cheaper.
    /// </summary>
    internal const string KeptPlanSettings = " SET search_path = '' SET plan_cache_mode = force_generic_plan";

    /// <summary>
    /// The <c>SELECT</c> of a function as <c>pg_proc.prosrc</c> holds it. For a function that the script wrote with
    /// <see cref="ContributedFunction.KeepsPlan"/>, that is the text between the lines of the PL/pgSQL block. For
    /// any other function it is <paramref name="source"/> itself. A start-up check that compares the body of a function in
    /// the database with the body it expects reads the stored body through this method.
    /// </summary>
    public static string SelectOf(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var block = source.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        foreach (var (start, end) in new[] { (RowsStart, RowsEnd), (ValueStart, ValueEnd) })
        {
            if (block.StartsWith(start, StringComparison.Ordinal) && block.EndsWith(end, StringComparison.Ordinal) && block.Length >= start.Length + end.Length)
            {
                return block[start.Length..^end.Length];
            }
        }

        return source;
    }

    /// <summary>
    /// A PL/pgSQL block that returns what <paramref name="select"/>, one <c>SELECT</c>, returns. Postgres plans a
    /// <c>sql</c> function with a <c>SET</c> clause again in every statement that calls it, and keeps the plan of a
    /// query in a PL/pgSQL function for the server connection. The block returns the rows the query returns at each
    /// call, and stores no rows.
    /// </summary>
    /// <remarks>
    /// <c>#variable_conflict use_column</c> reads a name that is both a parameter and a column as the column, as a
    /// <c>sql</c> function does. A function of one value returns the first row, or null without one, as a
    /// <c>sql</c> function does.
    /// </remarks>
    internal static string KeptPlanBlock(string returns, string select)
    {
        var query = select.Trim('\r', '\n').TrimEnd().TrimEnd(';').TrimEnd();
        var rows = returns.TrimStart().StartsWith("SETOF ", StringComparison.OrdinalIgnoreCase) || returns.TrimStart().StartsWith("TABLE", StringComparison.OrdinalIgnoreCase);
        return rows ? RowsStart + query + RowsEnd : ValueStart + query + ValueEnd;
    }
}
