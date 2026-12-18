namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>The settings of <see cref="EntityFrameworkBffSessionStore{TContext}"/>.</summary>
public sealed class BffSessionStoreOptions
{
    /// <summary>
    /// <c>TouchAsync</c> writes <see cref="BffSessionRow.LastSeenAt"/> only when the stored value is older than this.
    /// Default 5 minutes. <see cref="TimeSpan.Zero"/> writes on every call.
    /// </summary>
    public TimeSpan TouchInterval { get; set; } = TimeSpan.FromMinutes(5);
}
