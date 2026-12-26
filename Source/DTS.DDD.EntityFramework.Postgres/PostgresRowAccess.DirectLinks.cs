using System.Diagnostics.CodeAnalysis;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace DTS.DDD.EntityFramework.Postgres;

public static partial class PostgresRowAccess
{
    /// <summary>
    /// The tables of entities that a policy of a table below them skips, because the foreign keys give each row
    /// below them the key of the aggregate's row. Postgres checks the policies of every table that a policy reads, so
    /// a policy that reads each table in between makes Postgres check nested policies for every row.
    /// </summary>
    private sealed class DirectLinks
    {
        /// <summary>
        /// The tables with a contributed read policy that does not set <see cref="ContributedPolicy.RepeatsTheRoot"/>, and
        /// the tables a contribution keeps to itself. A policy of a table below reads these tables, so their policies still narrow it.
        /// </summary>
        private readonly HashSet<StoreObjectIdentifier> _withTheirOwnPolicies;

        /// <summary>The steps of the policies that skipped a table, for <see cref="CheckStatement"/>.</summary>
        private readonly HashSet<(StoreObjectIdentifier Below, StoreObjectIdentifier Parent, string Columns, string ParentColumns)> _relied = [];

        public DirectLinks(IReadOnlyList<Policy> contributed, IReadOnlySet<StoreObjectIdentifier> kept)
            => _withTheirOwnPolicies = [.. kept, .. contributed.Where(policy => policy.Command is "SELECT" or "ALL" && !policy.Declared.RepeatsTheRoot).Select(policy => policy.Table)];

        /// <summary>
        /// <paramref name="chain"/>, from <paramref name="entity"/> up to the root, without the tables that a policy for
        /// one role can skip. Call this method only for a role that a rule lets read the root. A role without a read
        /// policy on a table in between reads nothing of the tables below it.
        /// </summary>
        public IReadOnlyList<Link> Shorten(StoreObjectIdentifier entity, IReadOnlyList<Link> chain)
        {
            var shortened = new List<Link>();
            for (var start = 0; start < chain.Count;)
            {
                var link = chain[start];
                var end = start;
                while (end + 1 < chain.Count && !_withTheirOwnPolicies.Contains(chain[end].Parent) && TryJoin(chain[end], link, chain[end + 1], out var joined))
                {
                    var below = end == 0 ? entity : chain[end - 1].Parent;
                    _relied.Add((below, chain[end].Parent, Names(chain[end].Key.Select(column => column.Child)), Names(chain[end].Key.Select(column => column.Parent))));
                    link = joined;
                    end++;
                }

                shortened.Add(link);
                start = end + 1;
            }

            return shortened;
        }

        /// <summary>
        /// A block that stops the script when the database does not guarantee what the shorter policies rely on: a
        /// validated foreign key to each table they skip, and no read policy on that table that this toolkit did
        /// not write. Empty when no policy skips a table.
        /// </summary>
        public string CheckStatement()
        {
            if (_relied.Count == 0)
            {
                return string.Empty;
            }

            var rows = _relied
                .Select(step => $"({Name(step.Below)}, {Name(step.Parent)}, {step.Columns}, {step.ParentColumns})")
                .Order(StringComparer.Ordinal);

            return "\n" + Blocks(1, new StringBuilder()
                .Append("-- The policies above read the table of the aggregate directly. The script stops when a missing foreign key or a policy written by hand on a skipped table would change who reads a row.").Append('\n')
                .Append("DO $ddd$").Append('\n')
                .Append("DECLARE").Append('\n')
                .Append("    step record;").Append('\n')
                .Append("    named text;").Append('\n')
                .Append("BEGIN").Append('\n')
                .Append("    FOR step IN SELECT * FROM (VALUES").Append('\n')
                .Append("        ").Append(string.Join(",\n        ", rows)).Append('\n')
                .Append("    ) steps(below, parent, columns, parent_columns)").Append('\n')
                .Append("    LOOP").Append('\n')
                .Append("        IF NOT EXISTS (").Append('\n')
                .Append("            SELECT 1 FROM pg_catalog.pg_constraint f").Append('\n')
                .Append("            WHERE f.contype = 'f' AND f.convalidated").Append('\n')
                .Append("              AND f.conrelid = step.below::pg_catalog.regclass AND f.confrelid = step.parent::pg_catalog.regclass").Append('\n')
                .Append("              AND ARRAY(SELECT a.attname::text FROM unnest(f.conkey) WITH ORDINALITY k(number, position)").Append('\n')
                .Append("                        JOIN pg_catalog.pg_attribute a ON a.attrelid = f.conrelid AND a.attnum = k.number ORDER BY k.position) = step.columns").Append('\n')
                .Append("              AND ARRAY(SELECT a.attname::text FROM unnest(f.confkey) WITH ORDINALITY k(number, position)").Append('\n')
                .Append("                        JOIN pg_catalog.pg_attribute a ON a.attrelid = f.confrelid AND a.attnum = k.number ORDER BY k.position) = step.parent_columns) THEN").Append('\n')
                .Append("            RAISE EXCEPTION 'The policies of % rely on a validated foreign key to %, and the database has none.', step.below, step.parent").Append('\n')
                .Append("                USING HINT = 'Add the foreign key of the Entity Framework model in a migration before this script.';").Append('\n')
                .Append("        END IF;").Append('\n')
                .Append("        SELECT p.polname INTO named FROM pg_catalog.pg_policy p").Append('\n')
                .Append("        WHERE p.polrelid = step.parent::pg_catalog.regclass AND p.polcmd IN ('r', '*')").Append('\n')
                .Append("          AND pg_catalog.obj_description(p.oid, 'pg_policy') IS DISTINCT FROM ").Append(Literal(PolicyComment)).Append('\n')
                .Append("        LIMIT 1;").Append('\n')
                .Append("        IF FOUND THEN").Append('\n')
                .Append("            RAISE EXCEPTION 'The policy \"%\" on % would not reach the rows of %, because the policies of that table do not read %.', named, step.parent, step.below, step.parent").Append('\n')
                .Append("                USING HINT = 'Write the policy with an IRowAccessContribution. The policies of the tables below then read the table.';").Append('\n')
                .Append("        END IF;").Append('\n')
                .Append("    END LOOP;").Append('\n')
                .Append("END").Append('\n')
                .Append("$ddd$;").Append('\n')
                .ToString());

            static string Name(StoreObjectIdentifier table) => Literal(Quote(table.Schema ?? DefaultSchema) + "." + Quote(table.Name));
        }

        private static string Names(IEnumerable<string> columns) => $"ARRAY[{string.Join(", ", columns.Select(Literal))}]";
    }

    /// <summary>
    /// <paramref name="below"/>, a step up to a table, and <paramref name="above"/>, the step after it, as one step that
    /// skips the table in between. It is possible when the foreign key of <paramref name="step"/> to that table
    /// always holds and has every column that <paramref name="above"/> needs. The foreign key then guarantees that
    /// the row in between exists and names the same root.
    /// </summary>
    /// <param name="step">The model's own step to the table in between.</param>
    /// <param name="below">The step to the table in between, which may skip other tables already.</param>
    /// <param name="above">The step from the table in between to the next one.</param>
    /// <param name="joined">The one step.</param>
    private static bool TryJoin(Link step, Link below, Link above, [NotNullWhen(true)] out Link? joined)
    {
        joined = null;
        if (!step.AlwaysHolds)
        {
            return false;
        }

        var key = new List<(string Parent, string Child)>();
        foreach (var (parent, child) in above.Key)
        {
            var carried = below.Key.FirstOrDefault(column => column.Parent == child);
            if (carried.Child is null)
            {
                return false;
            }

            key.Add((parent, carried.Child));
        }

        joined = new Link(above.Parent, key, above.AlwaysHolds);
        return true;
    }

    /// <summary><paramref name="chain"/> as one step from the entity to the root, or null when a foreign key in between does not have the root's key.</summary>
    private static Link? DirectToTheRoot(IReadOnlyList<Link> chain)
    {
        var link = chain[0];
        for (var level = 1; level < chain.Count; level++)
        {
            if (!TryJoin(chain[level - 1], link, chain[level], out var joined))
            {
                return null;
            }

            link = joined;
        }

        return link;
    }

    /// <summary>Whether every row of <paramref name="table"/> has a parent by <paramref name="foreignKey"/>. Postgres does not check a foreign key that has a null column.</summary>
    private static bool AlwaysHolds(IForeignKey foreignKey, StoreObjectIdentifier table, StoreObjectIdentifier parent)
        => foreignKey.GetConstraintName(table, parent) is not null && foreignKey.Properties.All(property => !property.IsColumnNullable(table));
}
