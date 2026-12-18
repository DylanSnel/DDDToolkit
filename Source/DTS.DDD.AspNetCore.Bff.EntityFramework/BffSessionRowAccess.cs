using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.AspNetCore.Bff.EntityFramework;
using DTS.DDD.EntityFramework.Postgres;
using Microsoft.EntityFrameworkCore;

[assembly: RowAccessContribution(typeof(BffSessionRowAccess))]

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// The row level security (RLS) of the session table, which the Supabase export of every application that references
/// this package writes into the access file of the context that maps the table.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>The table gets RLS, and this contribution is the only one that writes its policies.</item>
/// <item>
/// One policy, for every command, lets the scoped system role (<c>ddd_system_in</c> by default) reach the rows while the
/// scope of the work is <see cref="EntityFrameworkBffSessionStore{TContext}.SystemScope"/>. The store runs as that work.
/// </item>
/// <item>
/// With the written privileges (the default on Supabase), the scoped system role gets <c>SELECT</c>, <c>INSERT</c>,
/// <c>DELETE</c> and <c>UPDATE</c> of <c>Tokens</c>, <c>ExpiresAt</c> and <c>LastSeenAt</c>. The signed-in user's role
/// and the anonymous role get no privilege and no policy, so PostgREST and a token in a browser reach no row.
/// </item>
/// </list>
/// </remarks>
public sealed class BffSessionRowAccess : IRowAccessContribution
{
    /// <summary>The name of the policy.</summary>
    public const string PolicyName = "BFF system work keeps the sessions";

    /// <inheritdoc />
    public string Owner => "bff";

    /// <inheritdoc />
    public RowAccessContributionResult? Contribute(DbContext context, RowAccessExport export)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.Model.FindEntityType(typeof(BffSessionRow)) is not { } sessions)
        {
            return null;
        }

        var scope = RowAccessModel.Literal(EntityFrameworkBffSessionStore<DbContext>.SystemScope);
        return new RowAccessContributionResult(
            Functions: [],
            Policies: [new ContributedPolicy(sessions, PolicyName, "ALL", RowAccessRoles.SystemIn, $"{{user:claim:scope}} = {scope}", null)],
            Statements: [],
            ExclusiveTables: [sessions]);
    }
}
