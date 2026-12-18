using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.Json;
using DTS.DDD.Access;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// The <see cref="IBffSessionStore"/> on Postgres, in the table that <c>modelBuilder.AddBffSessions()</c> maps into
/// <typeparamref name="TContext"/>. <c>AddBffEntityFrameworkStore&lt;TContext&gt;()</c> registers it.
/// </summary>
/// <remarks>
/// <para>
/// The BFF reads the session before <c>UseAuthentication</c>, so the request has no caller yet. Every method therefore
/// runs as scoped system work, <c>access.BeginSystem("bff")</c>. On Postgres with row level security (RLS) the queries
/// run as the scoped system role, <c>ddd_system_in</c> by default, and <see cref="BffSessionRowAccess"/> writes the one
/// policy that lets this role reach the table.
/// </para>
/// <para>
/// The store sends its own SQL and does not use the change tracker. A session never goes into the change tracker of
/// the request's context, and a <c>SaveChanges</c> of the application never writes one.
/// </para>
/// </remarks>
/// <typeparam name="TContext">The context that maps <see cref="BffSessionRow"/>.</typeparam>
public sealed class EntityFrameworkBffSessionStore<TContext> : IBffSessionStore
    where TContext : DbContext
{
    /// <summary>
    /// The Data Protection purpose of the tokens. The store adds the row's key as a second purpose, so the tokens of
    /// one row do not decrypt under the key of another row.
    /// </summary>
    public const string ProtectionPurpose = "DTS.DDD.AspNetCore.Bff.EntityFramework.Tokens.v1";

    /// <summary>The scope of the system work that the store runs as: <c>bff</c>. The table's policy checks it.</summary>
    public const string SystemScope = "bff";

    private const string PostgresProvider = "Npgsql.EntityFrameworkCore.PostgreSQL";

    private static readonly ConcurrentDictionary<IModel, Statements> StatementsByModel = new();

    private readonly TContext _context;
    private readonly AccessManager _access;
    private readonly IDataProtectionProvider _protection;
    private readonly BffSessionStoreOptions _options;

    /// <summary>Creates the store over the context of the current scope.</summary>
    public EntityFrameworkBffSessionStore(TContext context, AccessManager access, IDataProtectionProvider protection, IOptions<BffSessionStoreOptions> options)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(protection);
        ArgumentNullException.ThrowIfNull(options);

        _context = context;
        _access = access;
        _protection = protection;
        _options = options.Value;
    }

    private DbSet<BffSessionRow> Rows => _context.Set<BffSessionRow>();

    /// <inheritdoc />
    public async Task CreateAsync(BffSession session, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(session);
        EnsureKey(session.Key);
        ArgumentException.ThrowIfNullOrWhiteSpace(session.UserId);

        var statements = StatementsOf();
        using (_access.BeginSystem(SystemScope))
        {
            await _context.Database.ExecuteSqlAsync(
                FormattableStringFactory.Create(
                    statements.Insert,
                    session.Key,
                    session.UserId,
                    Protect(session.Key, session.Tokens),
                    session.Tokens.ExpiresAt.ToUniversalTime(),
                    session.CreatedAt.ToUniversalTime(),
                    session.LastSeenAt.ToUniversalTime()),
                cancellationToken);
        }
    }

    /// <inheritdoc />
    /// <exception cref="System.Security.Cryptography.CryptographicException">
    /// The tokens of the row do not decrypt, for example because this instance has another Data Protection key ring.
    /// </exception>
    public async Task<BffSession?> FindAsync(string key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        StatementsOf();

        BffSessionRow? row;
        using (_access.BeginSystem(SystemScope))
        {
            row = await Rows.AsNoTracking().Where(each => each.Key == key).SingleOrDefaultAsync(cancellationToken);
        }

        return row is null ? null : ToSession(row);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The store sends <c>SELECT … FOR UPDATE</c> on the row in a transaction, and calls <paramref name="refresh"/> while
    /// it holds the lock. A second instance that refreshes the same session waits for the lock, reads the new tokens
    /// and returns them without a call. When <paramref name="refresh"/> throws, for example because the provider refused
    /// the refresh token, the store rolls back, keeps the row as it was and rethrows the exception. The caller decides
    /// whether to delete the session.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The context already has a transaction.</exception>
    public async Task<BffSession?> RefreshAsync(
        string key,
        DateTimeOffset refreshBefore,
        Func<BffSession, CancellationToken, Task<BffTokens>> refresh,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(refresh);

        var statements = StatementsOf();
        if (_context.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                $"The BFF session store refreshes a session in a transaction of its own, and {typeof(TContext).Name} already has a transaction. Refresh the session before the transaction begins.");
        }

        using (_access.BeginSystem(SystemScope))
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var rows = await Rows
                .FromSql(FormattableStringFactory.Create(statements.SelectForUpdate, key))
                .AsNoTracking()
                .ToListAsync(cancellationToken);
            if (rows.Count == 0)
            {
                return null;
            }

            var session = ToSession(rows[0]);
            if (session.Tokens.ExpiresAt > refreshBefore)
            {
                await transaction.CommitAsync(cancellationToken);
                return session;
            }

            var tokens = await refresh(session, cancellationToken)
                ?? throw new InvalidOperationException("The refresh delegate of the BFF session store returned no tokens.");

            var protectedTokens = Protect(key, tokens);
            var expiresAt = tokens.ExpiresAt.ToUniversalTime();
            await Rows
                .Where(each => each.Key == key)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(each => each.Tokens, protectedTokens)
                        .SetProperty(each => each.ExpiresAt, expiresAt),
                    cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return session with { Tokens = tokens };
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// One <c>UPDATE</c> with the condition <c>LastSeenAt &lt; lastSeenAt - TouchInterval</c>. Within
    /// <see cref="BffSessionStoreOptions.TouchInterval"/> of the stored value the statement matches no row and writes
    /// nothing.
    /// </remarks>
    public async Task TouchAsync(string key, DateTimeOffset lastSeenAt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        StatementsOf();

        var at = lastSeenAt.ToUniversalTime();
        var writtenBefore = at - _options.TouchInterval;
        using (_access.BeginSystem(SystemScope))
        {
            await Rows
                .Where(each => each.Key == key && each.LastSeenAt < writtenBefore)
                .ExecuteUpdateAsync(setters => setters.SetProperty(each => each.LastSeenAt, at), cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        StatementsOf();

        using (_access.BeginSystem(SystemScope))
        {
            await Rows.Where(each => each.Key == key).ExecuteDeleteAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public async Task DeleteForUserAsync(string userId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(userId);
        StatementsOf();

        using (_access.BeginSystem(SystemScope))
        {
            await Rows.Where(each => each.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        }
    }

    private BffSession ToSession(BffSessionRow row)
    {
        var json = _protection.CreateProtector(ProtectionPurpose, row.Key).Unprotect(row.Tokens);
        var pair = JsonSerializer.Deserialize<TokenPair>(json)
            ?? throw new InvalidOperationException($"The tokens of a BFF session in {typeof(TContext).Name} decrypt to no value.");
        return new BffSession(row.Key, row.UserId, new BffTokens(pair.Access, pair.Refresh, row.ExpiresAt), row.CreatedAt, row.LastSeenAt);
    }

    private string Protect(string key, BffTokens tokens)
        => _protection.CreateProtector(ProtectionPurpose, key).Protect(JsonSerializer.Serialize(new TokenPair(tokens.AccessToken, tokens.RefreshToken)));

    private static void EnsureKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != BffSessionRow.KeyLength || !key.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException($"The key of a BFF session is the SHA-256 hash of the cookie value as {BffSessionRow.KeyLength} lowercase hex characters.", nameof(key));
        }
    }

    /// <summary>The SQL of the store for the context's model, written once per model.</summary>
    /// <exception cref="NotSupportedException">The context is not on Postgres.</exception>
    /// <exception cref="InvalidOperationException">The model does not map <see cref="BffSessionRow"/>.</exception>
    private Statements StatementsOf()
    {
        if (_context.Database.ProviderName != PostgresProvider)
        {
            throw new NotSupportedException(
                $"The Entity Framework store of the BFF sessions runs on Postgres only, and {typeof(TContext).Name} uses {_context.Database.ProviderName}. The refresh needs SELECT … FOR UPDATE.");
        }

        return StatementsByModel.GetOrAdd(_context.Model, static (model, context) => Statements.For(model, context), _context);
    }

    private sealed record TokenPair(string Access, string Refresh);

    /// <summary>The statements that the store writes as SQL, with the table's and the columns' names from the model.</summary>
    private sealed record Statements(string Insert, string SelectForUpdate)
    {
        public static Statements For(IModel model, DbContext context)
        {
            var entity = model.FindEntityType(typeof(BffSessionRow))
                ?? throw new InvalidOperationException(
                    $"{context.GetType().Name} does not map the BFF sessions. Call modelBuilder.AddBffSessions() in its OnModelCreating.");
            var sql = context.GetService<ISqlGenerationHelper>();
            var table = StoreObjectIdentifier.Table(entity.GetTableName()!, entity.GetSchema());
            string Column(string property) => sql.DelimitIdentifier(entity.FindProperty(property)!.GetColumnName(table)!);

            var qualified = sql.DelimitIdentifier(table.Name, table.Schema);
            string[] columns =
            [
                Column(nameof(BffSessionRow.Key)),
                Column(nameof(BffSessionRow.UserId)),
                Column(nameof(BffSessionRow.Tokens)),
                Column(nameof(BffSessionRow.ExpiresAt)),
                Column(nameof(BffSessionRow.CreatedAt)),
                Column(nameof(BffSessionRow.LastSeenAt)),
            ];

            // {0} to {5} are the parameters of FormattableStringFactory.Create. Braces in a name are doubled, so a name
            // stays text and never becomes a parameter.
            static string Escaped(string name) => name.Replace("{", "{{", StringComparison.Ordinal).Replace("}", "}}", StringComparison.Ordinal);
            var names = string.Join(", ", columns.Select(Escaped));
            var insert = $"INSERT INTO {Escaped(qualified)} ({names}) VALUES ({{0}}, {{1}}, {{2}}, {{3}}, {{4}}, {{5}})";
            var selectForUpdate = $"SELECT {names} FROM {Escaped(qualified)} WHERE {Escaped(columns[0])} = {{0}} FOR UPDATE";
            return new Statements(insert, selectForUpdate);
        }
    }
}
