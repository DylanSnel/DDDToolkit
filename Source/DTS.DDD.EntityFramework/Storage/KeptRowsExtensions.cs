using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DTS.DDD.EntityFramework.Storage;

/// <summary>Marks a table of the application as a table that only grows. The event log is such a table.</summary>
public static class KeptRowsExtensions
{
    /// <summary>
    /// Marks the table of <typeparamref name="TEntity"/> as a table that only grows.
    /// <code>
    /// modelBuilder.Entity&lt;CatalogPriceChange&gt;().KeepRows(change =&gt; change.PricedAt, TimeSpan.FromDays(730));
    /// </code>
    /// <para>
    /// <c>DTS.DDD.EntityFramework.Postgres</c> reads the mark and writes the table's guard into every script of policies
    /// and every Supabase access file of the context. The triggers refuse every <c>UPDATE</c>, a <c>TRUNCATE</c>, and
    /// every <c>DELETE</c> of a row younger than <paramref name="keepFor"/>. The triggers refuse these statements for
    /// every role, also for the owner of the table.
    /// </para>
    /// <para>
    /// The mark needs no migration. A provider without that package, such as SQLite, has no guard.
    /// </para>
    /// </summary>
    /// <typeparam name="TEntity">The class whose table only grows.</typeparam>
    /// <param name="builder">The builder of the class.</param>
    /// <param name="recordedAt">The property that the age of a row is counted from.</param>
    /// <param name="keepFor">
    /// How long the table keeps a row before a <c>DELETE</c> may remove it, rounded up to whole seconds and at most a
    /// thousand years. <see langword="null"/>, the default, keeps every row for as long as the table exists.
    /// </param>
    /// <returns>The same builder.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="recordedAt"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="keepFor"/> is zero, negative or longer than a thousand years.</exception>
    public static EntityTypeBuilder<TEntity> KeepRows<TEntity>(
        this EntityTypeBuilder<TEntity> builder, Expression<Func<TEntity, DateTimeOffset>> recordedAt, TimeSpan? keepFor = null)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(recordedAt);
        var keepForSeconds = KeptRows.SecondsOf(keepFor, nameof(keepFor));

        // The annotations have plain values, so a migration snapshot can write them down. A table that keeps every row has no period.
        builder.HasAnnotation(KeptRows.AppendOnlyAnnotation, true);
        builder.HasAnnotation(KeptRows.RecordedAtAnnotation, recordedAt.GetMemberAccess().Name);
        if (keepForSeconds is { } seconds)
        {
            builder.HasAnnotation(KeptRows.KeepForSecondsAnnotation, seconds);
        }
        else
        {
            builder.Metadata.RemoveAnnotation(KeptRows.KeepForSecondsAnnotation);
        }

        return builder;
    }

    /// <summary>
    /// How long the table of <paramref name="entityType"/> keeps a row, as <see cref="KeepRows{TEntity}"/> marked it, or
    /// <see langword="null"/> when the table keeps every row or has no mark.
    /// </summary>
    /// <param name="entityType">The class, from the model of the context.</param>
    /// <exception cref="ArgumentNullException"><paramref name="entityType"/> is null.</exception>
    public static TimeSpan? RowsKeptFor(this IReadOnlyEntityType entityType)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        return KeptRows.KeepForSecondsOf(entityType) is { } seconds ? TimeSpan.FromSeconds(seconds) : null;
    }
}
