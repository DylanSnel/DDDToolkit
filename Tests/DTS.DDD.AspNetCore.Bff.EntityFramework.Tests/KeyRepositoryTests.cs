using DTS.DDD.Access;
using DTS.DDD.AspNetCore.Bff.EntityFramework.Tests.Infrastructure;
using DTS.DDD.EntityFramework;
using DTS.DDD.EntityFramework.Postgres;
using FluentAssertions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework.Tests;

/// <summary>
/// The Data Protection key ring in the key table, under row level security: two instances of the API at Harbor Works
/// share one key ring, so a value that one instance protects decrypts on the other and after a restart.
/// </summary>
public sealed class KeyRepositoryTests(SessionPostgres postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_script_lets_only_the_scoped_system_role_of_the_bff_scope_read_and_add_keys()
    {
        var options = new DbContextOptionsBuilder<SessionContext>().UseNpgsql("Host=unused").Options;
        using var context = new SessionContext(options);

        var script = PostgresRowAccess.Script(context, [], [], new RowAccessExport { Contributions = [new BffSessionRowAccess()], WriteGrants = true });

        script.Should().Contain("ALTER TABLE \"Bff\".\"DataProtectionKeys\" ENABLE ROW LEVEL SECURITY;");
        script.Should().Contain($"CREATE POLICY \"{BffSessionRowAccess.KeysPolicyName} (select) for ddd_system_in\" ON \"Bff\".\"DataProtectionKeys\"");
        script.Should().Contain("GRANT SELECT, INSERT, DELETE ON TABLE \"Bff\".\"DataProtectionKeys\" TO ddd_system_in;");
        script.Should().NotContain("ON TABLE \"Bff\".\"DataProtectionKeys\" TO authenticated").And.NotContain("ON TABLE \"Bff\".\"DataProtectionKeys\" TO anon");
        script.Should().NotContain("GRANT UPDATE (\"CreatedAt\"").And.NotContain("GRANT UPDATE (\"Xml\"");
    }

    [Fact]
    public async Task A_value_protected_by_one_instance_decrypts_on_another_instance_and_after_a_restart()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation, rowLevelSecurity: true);

        string protectedValue;
        await using (var first = Instance(host.ConnectionString))
        {
            // Ada is the caller of the request. The repository still reads and writes as its system work.
            using (first.GetRequiredService<AccessManager>().BeginAs(Guid.NewGuid()))
            {
                protectedValue = Protector(first).Protect("tokens of ada");
            }
        }

        (await host.ScalarAsync("SELECT count(*) FROM \"Bff\".\"DataProtectionKeys\"", Cancellation)).Should().Be(1L);

        await using var second = Instance(host.ConnectionString);
        Protector(second).Unprotect(protectedValue).Should().Be("tokens of ada");
    }

    [Fact]
    public async Task The_roles_of_a_signed_in_user_and_an_anonymous_caller_reach_no_key()
    {
        await using var host = await SessionHost.CreateAsync(postgres, Cancellation, rowLevelSecurity: true);
        await using (var instance = Instance(host.ConnectionString))
        {
            Protector(instance).Protect("tokens of rhea");
        }

        foreach (var role in (string[])["authenticated", "anon"])
        {
            var read = () => CountAsRoleAsync(host, role);
            (await read.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501", $"{role} has no privilege on the table");
        }
    }

    /// <summary>One instance of the application: its own service provider over the database of the test.</summary>
    private static ServiceProvider Instance(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDDDToolkitEntityFramework();
        services.AddPostgresRowLevelSecurity();
        services.AddDbContext<SessionContext>((provider, options) => options.UseNpgsql(connectionString).UseDDDToolkit(provider));
        services.AddDataProtection().SetApplicationName("harbor-works").PersistKeysToBffTable<SessionContext>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private static IDataProtector Protector(IServiceProvider services) =>
        services.GetRequiredService<IDataProtectionProvider>().CreateProtector("tests");

    private static async Task<long> CountAsRoleAsync(SessionHost host, string role)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var transaction = await connection.BeginTransactionAsync(Cancellation);
        await using (var set = new NpgsqlCommand($"SELECT set_config('request.jwt.claims', '{{\"role\":\"{role}\"}}', true); SET LOCAL ROLE {role};", connection, transaction))
        {
            await set.ExecuteNonQueryAsync(Cancellation);
        }

        await using var count = new NpgsqlCommand("SELECT count(*) FROM \"Bff\".\"DataProtectionKeys\"", connection, transaction);
        return (long)(await count.ExecuteScalarAsync(Cancellation))!;
    }
}
