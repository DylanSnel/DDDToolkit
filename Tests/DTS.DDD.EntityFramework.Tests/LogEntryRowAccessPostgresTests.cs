using DTS.DDD.Abstractions.Access;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Access;
using DTS.DDD.EntityFramework.Postgres;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DTS.DDD.Results;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>The entry of a log. The class belongs to no aggregate.</summary>
public sealed class DepotLogEntry
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid WrittenBy { get; init; }

    public bool IsPublic { get; init; }

    public string Text { get; init; } = string.Empty;
}

/// <summary>A signed-in caller reads the public entries and the entries that the caller wrote.</summary>
[RowAccess<DepotLogEntry>(RowOperations.Read, To = [RowAccessRoles.User])]
public static partial class WritersReadTheirEntriesAndThePublicOnes
{
    public static bool Allows(DepotLogEntry entry, IRowUser user) => entry.IsPublic || entry.WrittenBy == user.Id;
}

/// <summary>The context that maps the log.</summary>
public sealed class DepotLogContext(DbContextOptions<DepotLogContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<DepotLogEntry>();
}

/// <summary><c>[RowAccess]</c> on a class outside every aggregate, on Postgres.</summary>
public sealed class LogEntryRowAccessPostgresTests(ExplicitCurrentUserPostgres postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_caller_reads_no_private_entry_of_somebody_else_and_cannot_add_an_entry()
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await using (var owner = new DepotLogContext(new DbContextOptionsBuilder<DepotLogContext>().UseNpgsql(database).Options))
        {
            var rule = RowAccessRule.For<DepotLogEntry>(
                "Writers read their entries and the public ones", RowOperations.Read, WritersReadTheirEntriesAndThePublicOnes.RowAccessSql, RowAccessRoles.User);
            await RunAsync(PostgresRowAccess.SetupScript(new PostgresRowLevelSecurityOptions()));
            await RunAsync(owner.Database.GenerateCreateScript());
            await RunAsync("GRANT SELECT, INSERT ON ALL TABLES IN SCHEMA public TO authenticated");
            await RunAsync(PostgresRowAccess.Script(owner, [rule]));
            owner.AddRange(
                new DepotLogEntry { WrittenBy = ApiaryDatabase.AliceId, Text = "Alice" },
                new DepotLogEntry { WrittenBy = ApiaryDatabase.BobId, Text = "Bob" },
                new DepotLogEntry { WrittenBy = ApiaryDatabase.AliceId, IsPublic = true, Text = "public" });
            await owner.SaveChangesAsync(Cancellation);
        }

        await using var host = Host(database);

        (await AsAsync(host, ApiaryDatabase.Bob, context => context.Set<DepotLogEntry>().Select(entry => entry.Text).ToListAsync(Cancellation)))
            .Should().BeEquivalentTo("Bob", "public");
        (await FluentActions.Awaiting(() => AsAsync(host, ApiaryDatabase.Bob, context =>
        {
            context.Add(new DepotLogEntry { WrittenBy = ApiaryDatabase.BobId, Text = "added" });
            return context.SaveChangesAsync(Cancellation);
        })).Should().ThrowAsync<ErrorException>())
            .WithInnerException<DbUpdateException>().WithInnerException<PostgresException>().Which.SqlState.Should().Be(PostgresErrorCodes.InsufficientPrivilege, "no rule lets a caller add an entry");

        async Task RunAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(database);
            await connection.OpenAsync(Cancellation);
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync(Cancellation);
        }
    }

    private static ServiceProvider Host(string database)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDDDToolkitEntityFramework(_ => { });
        services.AddPostgresRowLevelSecurity();
        services.AddDbContext<DepotLogContext>((provider, options) => options.UseNpgsql(database).UseDDDToolkit(provider).UsePostgresRowLevelSecurity(provider));
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
    }

    private static async Task<T> AsAsync<T>(IServiceProvider host, CurrentUserSnapshot caller, Func<DepotLogContext, Task<T>> work)
    {
        await using var scope = host.CreateAsyncScope();
        using var running = TestAccess.BeginAs(caller);
        return await work(scope.ServiceProvider.GetRequiredService<DepotLogContext>());
    }
}
