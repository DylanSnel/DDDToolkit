using System.Collections.Concurrent;
using System.Text;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using DotNet.Testcontainers.Networks;
using Npgsql;

[assembly: AssemblyFixture(typeof(DTS.DDD.Storage.Supabase.Tests.Infrastructure.SupabaseStorageStack))]

namespace DTS.DDD.Storage.Supabase.Tests.Infrastructure;

/// <summary>
/// Supabase's Storage server on Supabase's Postgres, with the images and settings of the Supabase CLI 2.119.0. One stack
/// for the run, started by the first test that asks. Without Docker the tests skip, unless DDDTOOLKIT_REQUIRE_CONTAINERS
/// is set.
/// </summary>
public sealed class SupabaseStorageStack : IAsyncLifetime
{
    /// <summary>A private bucket that takes PNG files of at most 2 MiB.</summary>
    public const string PngBucket = "profile-media";

    /// <summary>The JWT secret of the stack. It opens nothing outside the stack.</summary>
    private const string JwtSecret = "a-secret-for-the-storage-tests-of-at-least-32-characters";

    private const string Postgres = "supabase/postgres:17.11.0.002";
    private const string Storage = "supabase/storage-api:v1.79.28";
    private const int PostgresPort = 5432;
    private const int StoragePort = 5000;

    private static readonly TimeSpan StartTimeout = TimeSpan.FromMinutes(3);

    private readonly ConcurrentStack<IAsyncDisposable> _started = new();
    private readonly Lazy<Task<Uri?>> _storage;
    private string? _whyNot;

    public SupabaseStorageStack() => _storage = new(() => Task.Run(StartAsync));

    /// <summary>A token with the role service_role, which a bare storage container takes as the secret key.</summary>
    public static string ServiceKey { get; } = Token("service_role");

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (_storage.IsValueCreated)
        {
            try
            {
                await _storage.Value;
            }
            catch (Exception)
            {
                // The tests that asked have reported the failure.
            }
        }

        while (_started.TryPop(out var resource))
        {
            await resource.DisposeAsync();
        }
    }

    /// <summary>A client of the stack's Storage, the caller's to dispose. Skips the test without Docker.</summary>
    public async Task<SupabaseStorage> ClientAsync(CancellationToken cancellationToken)
    {
        var url = await _storage.Value.WaitAsync(cancellationToken);
        RequiredContainers.EnforceOrSkip(
            url is not null,
            RequiredContainers.Required,
            "Supabase's Postgres image",
            $"'{Postgres}' could not be started, as on a machine without Docker ({_whyNot}). The calls to Supabase Storage are not covered here.");
        return new SupabaseStorage(new SupabaseStorageOptions { StorageUrl = url!.ToString() }, ServiceKey);
    }

    private async Task<Uri?> StartAsync()
    {
        var cancellation = CancellationToken.None;
        var password = Guid.NewGuid().ToString("N");
        var storagePassword = Guid.NewGuid().ToString("N");

        INetwork network;
        IContainer database;
        try
        {
            network = new NetworkBuilder().Build();
            _started.Push(network);
            await network.CreateAsync(cancellation);

            database = new ContainerBuilder(Postgres)
                .WithNetwork(network)
                .WithNetworkAliases("db")
                .WithEnvironment("POSTGRES_PASSWORD", password)
                .WithPortBinding(PostgresPort, assignRandomHostPort: true)
                .WithCommand("postgres", "-D", "/etc/postgresql", "-c", "fsync=off", "-c", "synchronous_commit=off")
                .WithWaitStrategy(Wait.ForUnixContainer().UntilCommandIsCompleted(
                    ["pg_isready", "-U", "supabase_admin", "-h", "localhost"],
                    wait => wait.WithTimeout(StartTimeout)))
                .Build();
            _started.Push(database);
            await database.StartAsync(cancellation);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _whyNot = exception.Message.Trim();
            return null;
        }

        var asSuperuser = new NpgsqlConnectionStringBuilder
        {
            Host = database.Hostname,
            Port = database.GetMappedPublicPort(PostgresPort),
            Database = "postgres",
            Username = "supabase_admin",
            Password = password,
            Pooling = false,
        }.ConnectionString;

        // The platform gives the role of Storage a password. The image makes the role without one.
        await ExecuteAsync(asSuperuser, $"ALTER ROLE supabase_storage_admin WITH PASSWORD '{storagePassword}'");

        // Storage migrates the storage schema before it answers /status.
        var storage = new ContainerBuilder(Storage)
            .WithNetwork(network)
            .WithEnvironment(new Dictionary<string, string>
            {
                ["ANON_KEY"] = Token("anon"),
                ["SERVICE_KEY"] = ServiceKey,
                ["AUTH_JWT_SECRET"] = JwtSecret,
                ["DATABASE_URL"] = $"postgres://supabase_storage_admin:{storagePassword}@db:{PostgresPort}/postgres",
                ["FILE_SIZE_LIMIT"] = "52428800",
                ["STORAGE_BACKEND"] = "file",
                ["FILE_STORAGE_BACKEND_PATH"] = "/mnt",
                ["TENANT_ID"] = "stub",
                ["STORAGE_S3_REGION"] = "local",
                ["GLOBAL_S3_BUCKET"] = "stub",
                ["SIGNED_UPLOAD_URL_EXPIRATION_TIME"] = "7200",
            })
            .WithPortBinding(StoragePort, assignRandomHostPort: true)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(
                request => request.ForPort(StoragePort).ForPath("/status"),
                wait => wait.WithTimeout(StartTimeout)))
            .Build();
        _started.Push(storage);
        await storage.StartAsync(cancellation);

        await ExecuteAsync(asSuperuser, $"""
            INSERT INTO storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
            VALUES ('{PngBucket}', '{PngBucket}', false, 2097152, ARRAY['image/png'])
            """);

        return new Uri($"http://{storage.Hostname}:{storage.GetMappedPublicPort(StoragePort)}/");
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    // HS256 with the stack's secret, as the Supabase CLI makes the keys of its local stack.
    private static string Token(string role)
    {
        static string Encode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var header = Encode(Encoding.UTF8.GetBytes("""{"alg":"HS256","typ":"JWT"}"""));
        var payload = Encode(Encoding.UTF8.GetBytes($$"""{"role":"{{role}}","iss":"supabase","iat":{{now}},"exp":{{now + 86400}}}"""));
        using var hmac = new System.Security.Cryptography.HMACSHA256(Encoding.UTF8.GetBytes(JwtSecret));
        return $"{header}.{payload}.{Encode(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{header}.{payload}")))}";
    }
}
