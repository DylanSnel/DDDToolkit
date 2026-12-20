using DTS.DDD.EntityFramework;
using DTS.DDD.EntityFramework.Postgres;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework.Tests.Infrastructure;

/// <summary>The context of the tests. It maps the session table and the key table as an application maps them.</summary>
public sealed class SessionContext(DbContextOptions<SessionContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddBffSessions().AddBffKeys();
}

/// <summary>A service provider with the store over <see cref="SessionContext"/> on a database of one test.</summary>
public sealed class SessionHost : IAsyncDisposable
{
    private SessionHost(string connectionString, ServiceProvider services)
    {
        ConnectionString = connectionString;
        Services = services;
    }

    public string ConnectionString { get; }

    public ServiceProvider Services { get; }

    /// <summary>
    /// A host on a new database with the session table. With <paramref name="rowLevelSecurity"/> every query runs as its
    /// caller, and the database has the policies and privileges that the Supabase export writes for the table.
    /// </summary>
    public static async Task<SessionHost> CreateAsync(
        SessionPostgres postgres,
        CancellationToken cancellationToken,
        bool rowLevelSecurity = false,
        Action<BffSessionStoreOptions>? configure = null,
        Action<IServiceCollection>? services = null)
    {
        var connectionString = await postgres.CreateDatabaseAsync(cancellationToken);
        var collection = new ServiceCollection();
        collection.AddLogging();
        collection.AddDataProtection().UseEphemeralDataProtectionProvider();
        collection.AddDDDToolkitEntityFramework();
        if (rowLevelSecurity)
        {
            collection.AddPostgresRowLevelSecurity();
        }

        collection.AddDbContext<SessionContext>((provider, options) => options.UseNpgsql(connectionString).UseDDDToolkit(provider));
        collection.AddBffEntityFrameworkStore<SessionContext>(configure);
        services?.Invoke(collection);

        var host = new SessionHost(connectionString, collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true }));
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<SessionContext>();
        await context.Database.EnsureCreatedAsync(cancellationToken);
        if (rowLevelSecurity)
        {
            var script = PostgresRowAccess.SetupScript()
                + PostgresRowAccess.Script(context, [], [], new RowAccessExport { Contributions = [new BffSessionRowAccess()], WriteGrants = true });
            await host.ExecuteAsync(script, cancellationToken);
        }

        return host;
    }

    /// <summary>Runs <paramref name="sql"/> as the superuser, past every policy.</summary>
    public async Task ExecuteAsync(string sql, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>The first column of the first row of <paramref name="sql"/>, run as the superuser.</summary>
    public async Task<object?> ScalarAsync(string sql, CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    /// <summary>Runs <paramref name="work"/> with the store of a new scope, as one request does.</summary>
    public async Task<T> InScopeAsync<T>(Func<IBffSessionStore, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<IBffSessionStore>());
    }

    /// <inheritdoc cref="InScopeAsync{T}"/>
    public async Task InScopeAsync(Func<IBffSessionStore, Task> work)
    {
        await using var scope = Services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<IBffSessionStore>());
    }

    public ValueTask DisposeAsync() => Services.DisposeAsync();
}
