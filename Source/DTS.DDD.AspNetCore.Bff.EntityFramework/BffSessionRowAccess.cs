using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.AspNetCore.Bff.EntityFramework;
using DTS.DDD.EntityFramework.Postgres;
using Microsoft.EntityFrameworkCore;

[assembly: RowAccessContribution(typeof(BffSessionRowAccess))]

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// The row level security (RLS) of the session table and the key table, which the Supabase export of every application
/// that references this package writes into the access file of the context that maps the tables.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Each table gets RLS, and this contribution is the only one that writes its policies.</item>
/// <item>
/// One policy per table, for every command, lets the scoped system role (<c>ddd_system_in</c> by default) reach the rows
/// while the scope of the work is <see cref="EntityFrameworkBffSessionStore{TContext}.SystemScope"/>. The store and
/// <see cref="EntityFrameworkBffKeyRepository{TContext}"/> run as that work.
/// </item>
/// <item>
/// With the written privileges (the default on Supabase), the scoped system role gets <c>SELECT</c>, <c>INSERT</c>,
/// <c>DELETE</c> and <c>UPDATE</c> of <c>Tokens</c>, <c>ExpiresAt</c> and <c>LastSeenAt</c> on the session table, and
/// <c>SELECT</c>, <c>INSERT</c> and <c>DELETE</c> on the key table. The signed-in user's role and the anonymous role get
/// no privilege and no policy, so PostgREST and a token in a browser reach no row.
/// </item>
/// </list>
/// </remarks>
public sealed class BffSessionRowAccess : IRowAccessContribution
{
    /// <summary>The name of the policy of the session table.</summary>
    public const string PolicyName = "BFF system work keeps the sessions";

    /// <summary>
    /// The name of the policy of the key table. A policy name with its command and role stays within the 63 characters
    /// of a Postgres name.
    /// </summary>
    public const string KeysPolicyName = "BFF system work keeps the keys";

    /// <inheritdoc />
    public string Owner => "bff";

    /// <inheritdoc />
    public RowAccessContributionResult? Contribute(DbContext context, RowAccessExport export)
    {
        ArgumentNullException.ThrowIfNull(context);

        var sessions = context.Model.FindEntityType(typeof(BffSessionRow));
        var keys = context.Model.FindEntityType(typeof(BffKeyRow));
        if (sessions is null && keys is null)
        {
            return null;
        }

        var condition = $"{{user:claim:scope}} = {RowAccessModel.Literal(EntityFrameworkBffSessionStore<DbContext>.SystemScope)}";
        var tables = new[] { (Table: sessions, Name: PolicyName), (Table: keys, Name: KeysPolicyName) }
            .Where(each => each.Table is not null)
            .ToList();
        return new RowAccessContributionResult(
            Functions: [],
            Policies: [.. tables.Select(each => new ContributedPolicy(each.Table!, each.Name, "ALL", RowAccessRoles.SystemIn, condition, null))],
            Statements: [],
            ExclusiveTables: [.. tables.Select(each => each.Table!)]);
    }
}
