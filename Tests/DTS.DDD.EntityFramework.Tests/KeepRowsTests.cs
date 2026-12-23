using DTS.DDD.EntityFramework.Postgres;
using DTS.DDD.EntityFramework.Storage;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// <c>KeepRows</c> on a table of the application's own. The access script then has the same guard as for an event log.
/// </summary>
public sealed class KeepRowsTests(ExplicitCurrentUserPostgres postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_period_is_read_back_from_the_model()
    {
        using var context = Ledger("Host=nowhere.invalid");

        context.Model.FindEntityType(typeof(Payment))!.RowsKeptFor().Should().Be(TimeSpan.FromDays(30));
        context.Model.FindEntityType(typeof(Correction))!.RowsKeptFor().Should().BeNull("a table without a period keeps every row");
        context.Model.FindEntityType(typeof(Draft))!.RowsKeptFor().Should().BeNull("a table without the mark has no period");
    }

    [Fact]
    public void A_period_that_is_not_positive_is_refused()
    {
        var map = () => new ModelBuilder().Entity<Payment>().KeepRows(payment => payment.PaidAt, TimeSpan.Zero);

        map.Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("keepFor");
    }

    [Fact]
    public async Task The_guard_refuses_a_change_and_an_early_delete_for_the_owner_of_the_table()
    {
        var database = await postgres.CreateDatabaseAsync(Cancellation);
        await using var context = Ledger(database);
        await RunAsync(PostgresRowAccess.SetupScript(new PostgresRowLevelSecurityOptions()));
        await RunAsync(context.Database.GenerateCreateScript());
        await RunAsync(PostgresRowAccess.Script(context, []));
        context.Add(new Payment { Id = 1, Amount = 10, PaidAt = DateTimeOffset.UtcNow.AddDays(-29) });
        context.Add(new Payment { Id = 2, Amount = 20, PaidAt = DateTimeOffset.UtcNow.AddDays(-31) });
        context.Add(new Correction { Id = 1, MadeAt = DateTimeOffset.UtcNow.AddYears(-20) });
        context.Add(new Draft { Id = 1 });
        await context.SaveChangesAsync(Cancellation);

        await RefusedAsync("UPDATE \"Payment\" SET \"Amount\" = 11 WHERE \"Id\" = 2");
        await RefusedAsync("DELETE FROM \"Payment\" WHERE \"Id\" = 1");
        await RefusedAsync("DELETE FROM \"Correction\"");
        await RefusedAsync("TRUNCATE \"Payment\"");
        await RunAsync("DELETE FROM \"Payment\" WHERE \"Id\" = 2");
        await RunAsync("DELETE FROM \"Draft\"");

        (await context.Set<Payment>().AsNoTracking().Select(payment => payment.Id).ToListAsync(Cancellation)).Should().Equal(1);

        async Task RunAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(database);
            await connection.OpenAsync(Cancellation);
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync(Cancellation);
        }

        async Task RefusedAsync(string sql)
            => (await FluentActions.Awaiting(() => RunAsync(sql)).Should().ThrowAsync<PostgresException>(sql))
                .Which.MessageText.Should().Be(PostgresRowAccess.KeptRowsRefusal);
    }

    private static LedgerContext Ledger(string connectionString)
        => new(new DbContextOptionsBuilder<LedgerContext>().UseNpgsql(connectionString).Options);

    private sealed class LedgerContext(DbContextOptions<LedgerContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Payment>().KeepRows(payment => payment.PaidAt, TimeSpan.FromDays(30));
            modelBuilder.Entity<Correction>().KeepRows(correction => correction.MadeAt);
            modelBuilder.Entity<Draft>();
        }
    }

    private sealed class Payment
    {
        public int Id { get; init; }

        public decimal Amount { get; init; }

        public DateTimeOffset PaidAt { get; init; }
    }

    private sealed class Correction
    {
        public int Id { get; init; }

        public DateTimeOffset MadeAt { get; init; }
    }

    private sealed class Draft
    {
        public int Id { get; init; }
    }
}
