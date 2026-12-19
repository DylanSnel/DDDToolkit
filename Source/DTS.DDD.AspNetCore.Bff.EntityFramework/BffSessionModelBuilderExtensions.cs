using DTS.DDD.EntityFramework.Conventions;
using Microsoft.EntityFrameworkCore;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>Maps the session table of <see cref="EntityFrameworkBffSessionStore{TContext}"/> into a context.</summary>
public static class BffSessionModelBuilderExtensions
{
    /// <summary>The schema of the table when none is given: <c>Bff</c>.</summary>
    public const string DefaultSchema = "Bff";

    /// <summary>The name of the table when none is given: <c>Sessions</c>.</summary>
    public const string DefaultTableName = "Sessions";

    /// <summary>
    /// Maps <see cref="BffSessionRow"/> to <paramref name="tableName"/> in <paramref name="schema"/>, with an index on
    /// <see cref="BffSessionRow.UserId"/>. Call it from <c>OnModelCreating</c> of the context that
    /// <c>AddBffEntityFrameworkStore&lt;TContext&gt;()</c> names. The table then comes with the context's next
    /// migration, and on Supabase with its <c>.ddd.sql</c> file.
    /// <code>
    /// protected override void OnModelCreating(ModelBuilder modelBuilder)
    /// {
    ///     modelBuilder.AddBffSessions();                                   // "Bff"."Sessions"
    ///     modelBuilder.AddBffSessions(tableName: "WebSessions", schema: "Auth");   // "Auth"."WebSessions"
    /// }
    /// </code>
    /// </summary>
    /// <param name="modelBuilder">The model being built.</param>
    /// <param name="tableName">The table to map to.</param>
    /// <param name="schema">The schema of the table, or <see langword="null"/> for the context's default schema.</param>
    /// <exception cref="ArgumentNullException"><paramref name="modelBuilder"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="tableName"/> is empty or white space.</exception>
    public static ModelBuilder AddBffSessions(this ModelBuilder modelBuilder, string tableName = DefaultTableName, string? schema = DefaultSchema)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);

        modelBuilder.Entity<BffSessionRow>(builder =>
        {
            builder.ToTable(tableName, schema);
            builder.HasKey(row => row.Key);
            builder.Property(row => row.Key).HasMaxLength(BffSessionRow.KeyLength).IsFixedLength().ValueGeneratedNever();
            builder.Property(row => row.UserId).HasMaxLength(BffSessionRow.MaxUserIdLength).IsRequired().IsFixedAfterInsert();
            builder.Property(row => row.Tokens).IsRequired();
            builder.Property(row => row.ExpiresAt);
            builder.Property(row => row.CreatedAt).IsFixedAfterInsert();
            builder.Property(row => row.LastSeenAt);
            builder.HasIndex(row => row.UserId);
        });

        return modelBuilder;
    }
}
