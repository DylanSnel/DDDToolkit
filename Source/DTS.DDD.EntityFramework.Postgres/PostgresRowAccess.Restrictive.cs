using System.Text;
using DTS.DDD.Abstractions.Attributes;
using Microsoft.EntityFrameworkCore.Metadata;

namespace DTS.DDD.EntityFramework.Postgres;

public static partial class PostgresRowAccess
{
    /// <summary>
    /// The commands a restrictive rule narrows on an entity's table, or a table that follows the aggregate, with the
    /// operations of the rule that narrow each: changing the aggregate is adding, changing and removing the rows of its
    /// entities, as it is for a rule that allows.
    /// </summary>
    /// <remarks>
    /// A restrictive rule for <see cref="RowOperations.Create"/> narrows the aggregate's table only. The new rows of its entities
    /// need the aggregate's row, which the policy on that table refuses. The INSERT on the table of an entity is the same for a new
    /// aggregate and for a change that adds an entity, so a policy on that table would also refuse the change.
    /// </remarks>
    private static readonly (string Command, RowOperations Operations)[] FollowingCommands =
    [
        ("SELECT", RowOperations.Read),
        ("INSERT", RowOperations.Change),
        ("UPDATE", RowOperations.Change),
        ("DELETE", RowOperations.Remove | RowOperations.Change),
    ];

    /// <summary>
    /// The policies of the restrictive rules: for each rule, each role it is for and each command it narrows, a
    /// <c>RESTRICTIVE</c> policy on the aggregate's table, on the tables of its entities, and on the tables a
    /// contribution says follow the aggregate. Postgres lets a row through only where a permissive policy allows it
    /// and every restrictive one does too, so these never allow anything; they hold back the roles they are for
    /// and nobody else, so a package's own work, and its functions that run as their owner, are not held back.
    /// </summary>
    /// <remarks>
    /// On the aggregate's table the condition is asked of the row as it is. On an entity's table, a condition that
    /// reads the aggregate's row is asked of the aggregate's row it belongs to, under the caller's own policies; one
    /// that reads nothing of the row, a question about the caller alone, is asked as it is, so it holds alike on every
    /// table. A table that follows the aggregate without being one of its entities in the model, such as the closure
    /// of an organization's tree, has no row of the aggregate to ask about: a rule that reads the row is refused there.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// A restrictive rule narrows a table nothing lets anybody use, or reads the aggregate's row where a table follows
    /// the aggregate.
    /// </exception>
    private static string RestrictiveRuleStatements(Prepared prepared, Writing writing, HashSet<StoreObjectIdentifier> secured, DirectLinks direct, PolicyNames policyNames)
    {
        var rules = prepared.Rules.Where(rule => rule.Restrictive)
            .Distinct()
            .OrderBy(rule => rule.AggregateTypeName, StringComparer.Ordinal)
            .ThenBy(rule => rule.Name, StringComparer.Ordinal)
            .ToList();
        if (rules.Count == 0)
        {
            return string.Empty;
        }

        var context = prepared.Context;
        var sql = writing.Sql;
        var followers = prepared.Contributions
            .SelectMany(contributed => (contributed.Result.Following ?? new Dictionary<IEntityType, IEntityType>()).Select(pair => (Table: TableOf(pair.Key), Aggregate: pair.Value)))
            .ToList();

        var statements = new StringBuilder();
        foreach (var rule in rules)
        {
            var root = RootOf(context, rule.AggregateTypeName);
            var table = TableOf(root);
            var filler = new Filler($"the rule '{rule.Name}'", root, table, writing, rootAlias: null);
            var condition = OfItsType(root, table, filler.Fill(rule.Sql), alias: null);
            var readsTheRow = filler.ReadsTheRow;

            var narrowed = new List<(StoreObjectIdentifier Table, IReadOnlyList<string> Commands, Func<string, string> Condition)>
            {
                (table, [.. RootCommands.Where(each => rule.Operations.HasFlag(each.Operation)).Select(each => each.Command)], _ => condition),
            };

            List<string> following = [.. FollowingCommands.Where(each => (rule.Operations & each.Operations) != 0).Select(each => each.Command)];
            var aboutTheRoot = readsTheRow ? Condition(root, table, rule, writing, RootAlias) : condition;

            // The roles that read the aggregate by a rule, and so every table of its entities. A policy for one of them skips the tables in between.
            var readers = prepared.Rules
                .Where(each => !each.Restrictive && !each.IsColumnRule && each.AggregateTypeName == rule.AggregateTypeName && each.Operations.HasFlag(RowOperations.Read))
                .SelectMany(each => prepared.Roles[each])
                .ToHashSet(StringComparer.Ordinal);

            foreach (var (entity, chain, _) in EntitiesOf(root, table, []))
            {
                narrowed.Add((entity, following, role => readsTheRow ? Written(entity, readers.Contains(role) ? direct.Shorten(entity, chain) : chain, aboutTheRoot, sql)! : condition));
            }

            foreach (var follower in followers.Where(each => each.Aggregate == root).Select(each => each.Table).Distinct())
            {
                if (readsTheRow)
                {
                    throw new InvalidOperationException(
                        $"The restrictive rule '{rule.Name}' reads a row of {root.ClrType.Name}, and {follower.DisplayName()} follows {root.ClrType.Name} without being one of its entities in the model, " +
                        $"so it has no row of {root.ClrType.Name} to ask about. Say it about the caller alone, as user.CurrentSeat<TSeat>() does, or narrow {root.ClrType.Name}'s own table with a rule of its own.");
                }

                narrowed.Add((follower, following, _ => condition));
            }

            foreach (var (onTable, commands, conditionFor) in narrowed)
            {
                if (!secured.Contains(onTable))
                {
                    throw new InvalidOperationException(
                        $"The restrictive rule '{rule.Name}' narrows {onTable.DisplayName()}, which no rule and no row access contribution lets anybody use, so there is nothing for it to narrow: " +
                        "a restrictive rule only takes away from what a permissive one allows. Give the aggregate a rule that allows, without Restrictive, or leave the rule out.");
                }

                var qualified = QualifiedTable(onTable, sql);
                foreach (var command in commands)
                {
                    foreach (var role in prepared.Roles[rule])
                    {
                        var name = policyNames.Claim(onTable, PolicyName($"{rule.Name} ({command.ToLowerInvariant()}) for {role}"), $"the restrictive rule '{rule.Name}' for {command} to {role}");
                        var about = conditionFor(role);
                        var clauses = command switch
                        {
                            "INSERT" => "    WITH CHECK " + Parenthesized(about),
                            "UPDATE" => "    USING " + Parenthesized(about) + "\n    WITH CHECK " + Parenthesized(about),
                            _ => "    USING " + Parenthesized(about),
                        };

                        statements.Append('\n')
                            .Append("-- ").Append(Commented(name)).Append(" is the restrictive rule '").Append(Commented(rule.Name)).Append("'")
                            .Append(onTable == table ? "" : " of " + Commented(table.Name))
                            .Append(": a row passes only where it allows it as well as a permissive policy, so it never allows more.").Append('\n')
                            .Append("CREATE POLICY ").Append(sql.DelimitIdentifier(name)).Append(" ON ").Append(qualified)
                            .Append(" AS RESTRICTIVE FOR ").Append(command).Append(" TO ").Append(sql.DelimitIdentifier(role)).Append('\n')
                            .Append(clauses).Append(";\n")
                            .Append("COMMENT ON POLICY ").Append(sql.DelimitIdentifier(name)).Append(" ON ").Append(qualified)
                            .Append(" IS ").Append(Literal(PolicyComment)).Append(";\n");
                    }
                }
            }
        }

        return statements.ToString();
    }
}
