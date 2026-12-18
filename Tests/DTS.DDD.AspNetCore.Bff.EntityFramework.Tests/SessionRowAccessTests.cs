using DTS.DDD.Access;
using DTS.DDD.AspNetCore.Bff.EntityFramework.Tests.Infrastructure;
using DTS.DDD.EntityFramework.Postgres;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework.Tests;

/// <summary>
/// The store under row level security, with the policy and the privileges of <see cref="BffSessionRowAccess"/>: the
/// store reaches the table as scoped system work, and the roles of a signed-in user and an anonymous caller do not.
/// </summary>
public sealed class SessionRowAccessTests(SessionPostgres postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_script_lets_only_the_scoped_system_role_of_the_bff_scope_reach_the_table()
    {
        var options = new DbContextOptionsBuilder<SessionContext>().UseNpgsql("Host=unused").Options;
        using var context = new SessionContext(options);

        var script = PostgresRowAccess.Script(context, [], [], new RowAccessExport { Contributions = [new BffSessionRowAccess()], WriteGrants = true });

        script.Should().Contain("ALTER TABLE \"Bff\".\"Sessions\" ENABLE ROW LEVEL SECURITY;");
        script.Should().Contain($"CREATE POLICY \"{BffSessionRowAccess.PolicyName} (select) for ddd_system_in\" ON \"Bff\".\"Sessions\"");
        script.Should().Contain("'bff'");
        script.Should().Contain("GRANT SELECT, INSERT, DELETE ON TABLE \"Bff\".\"Sessions\" TO ddd_system_in;");
        script.Should().Contain("GRANT UPDATE (\"ExpiresAt\", \"LastSeenAt\", \"Tokens\") ON TABLE \"Bff\".\"Sessions\" TO ddd_system_in;");
        script.Should().NotContain("ON TABLE \"Bff\".\"Sessions\" TO authenticated").And.NotContain("ON TABLE \"Bff\".\"Sessions\" TO anon");
    }

    [Fact]
    public async Task The_store_works_as_scoped_system_work_and_callers_reach_no_row()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation, rowLevelSecurity: true);
        var ada = SessionStoreTests.Session("ada-laptop", "ada", expiresAt: DateTimeOffset.UnixEpoch);
        var access = host.Services.GetRequiredService<AccessManager>();

        // Ada is the caller of the request, and the store still runs as its system work.
        using (access.BeginAs(Guid.NewGuid()))
        {
            await host.InScopeAsync(store => store.CreateAsync(ada, Cancellation));
            (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation))).Should().Be(ada);

            var fresh = new BffTokens("access-of-ada-2", "refresh-of-ada-2", DateTimeOffset.UnixEpoch.AddHours(1));
            var refreshed = await host.InScopeAsync(store => store.RefreshAsync(ada.Key, DateTimeOffset.UnixEpoch.AddMinutes(1), (_, _) => Task.FromResult(fresh), Cancellation));
            refreshed!.Tokens.Should().Be(fresh);

            await host.InScopeAsync(store => store.TouchAsync(ada.Key, ada.LastSeenAt.AddDays(1), Cancellation));
            (await host.InScopeAsync(store => store.FindAsync(ada.Key, Cancellation)))!.LastSeenAt.Should().Be(ada.LastSeenAt.AddDays(1));
        }

        foreach (var role in (string[])["authenticated", "anon"])
        {
            var read = () => AsRoleAsync(host, role, null);
            (await read.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501", $"{role} has no privilege on the table");
        }

        (await AsRoleAsync(host, "ddd_system_in", "projects")).Should().Be(0, "system work of another scope sees no row");
        (await AsRoleAsync(host, "ddd_system_in", EntityFrameworkBffSessionStore<SessionContext>.SystemScope)).Should().Be(1);

        await host.InScopeAsync(store => store.DeleteForUserAsync("ada", Cancellation));
        (await AsRoleAsync(host, "ddd_system_in", EntityFrameworkBffSessionStore<SessionContext>.SystemScope)).Should().Be(0);
    }

    /// <summary>Counts the rows as <paramref name="role"/>, with the claims of system work in <paramref name="scope"/>.</summary>
    private static async Task<long> AsRoleAsync(SessionHost host, string role, string? scope)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var transaction = await connection.BeginTransactionAsync(Cancellation);
        var claims = scope is null ? $"{{\"role\":\"{role}\"}}" : $"{{\"role\":\"{role}\",\"scope\":\"{scope}\"}}";
        await using (var set = new NpgsqlCommand($"SELECT set_config('request.jwt.claims', '{claims}', true); SET LOCAL ROLE {role};", connection, transaction))
        {
            await set.ExecuteNonQueryAsync(Cancellation);
        }

        await using var count = new NpgsqlCommand("SELECT count(*) FROM \"Bff\".\"Sessions\"", connection, transaction);
        return (long)(await count.ExecuteScalarAsync(Cancellation))!;
    }
}
