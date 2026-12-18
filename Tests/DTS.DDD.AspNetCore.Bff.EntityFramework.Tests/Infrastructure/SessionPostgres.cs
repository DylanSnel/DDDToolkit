using DTS.DDD.EntityFramework.Tests.Infrastructure;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(DTS.DDD.AspNetCore.Bff.EntityFramework.Tests.Infrastructure.SessionPostgres))]

namespace DTS.DDD.AspNetCore.Bff.EntityFramework.Tests.Infrastructure;

/// <summary>
/// One Postgres container for the run. It starts when the first test asks for a database. Each test gets a database of
/// its own. Without Docker every test skips, or fails where <see cref="RequiredContainers.Variable"/> is set.
/// </summary>
public sealed class SessionPostgres : IAsyncLifetime
{
    /// <summary>The image, the same as the provider tests use.</summary>
    public const string Image = "postgres:17.11";

    private readonly Lock _starting = new();
    private Task<PostgreSqlContainer?>? _start;
    private PostgreSqlContainer? _container;
    private int _databases;

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }

    /// <summary>A new database for the calling test, as the superuser's connection string.</summary>
    public async Task<string> CreateDatabaseAsync(CancellationToken cancellationToken)
    {
        Task<PostgreSqlContainer?> start;
        lock (_starting)
        {
            start = _start ??= Task.Run(StartAsync);
        }

        var container = await start.WaitAsync(cancellationToken);
        RequiredContainers.EnforceOrSkip(
            container is not null,
            RequiredContainers.Required,
            "PostgreSQL",
            $"No Docker here, so '{Image}' could not be started. The BFF session store is not covered on this machine.");

        var name = $"sessions_{Interlocked.Increment(ref _databases)}";
        var server = container!.GetConnectionString();
        await using (var connection = new NpgsqlConnection(server))
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        return new NpgsqlConnectionStringBuilder(server) { Database = name }.ConnectionString;
    }

    private async Task<PostgreSqlContainer?> StartAsync()
    {
        var container = new PostgreSqlBuilder(Image).Build();
        try
        {
            await container.StartAsync();
        }
        catch (Exception)
        {
            await container.DisposeAsync();
            return null;
        }

        _container = container;
        return container;
    }
}
