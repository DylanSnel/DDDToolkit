using System.Xml.Linq;
using DTS.DDD.Access;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// The Data Protection key ring in the table that <c>modelBuilder.AddBffKeys()</c> maps into
/// <typeparamref name="TContext"/>. <c>AddDataProtection().PersistKeysToBffTable&lt;TContext&gt;()</c> registers it.
/// Every instance of the application reads the same key ring, so a session that one instance wrote decrypts on every
/// other instance and after a restart.
/// </summary>
/// <remarks>
/// Data Protection calls the repository outside a request, for example at start-up and when it rotates a key. The
/// repository rents a context from a scope of its own and runs as scoped system work, <c>access.BeginSystem("bff")</c>,
/// the scope of <see cref="EntityFrameworkBffSessionStore{TContext}"/>. <see cref="BffSessionRowAccess"/> writes the
/// policy that lets the scoped system role reach the table.
/// </remarks>
/// <typeparam name="TContext">The context that maps <see cref="BffKeyRow"/>.</typeparam>
public sealed class EntityFrameworkBffKeyRepository<TContext> : IXmlRepository
    where TContext : DbContext
{
    private readonly IServiceScopeFactory _scopes;
    private readonly AccessManager _access;
    private readonly TimeProvider _time;

    /// <summary>Creates the repository. It rents a context from a new scope for each call.</summary>
    public EntityFrameworkBffKeyRepository(IServiceScopeFactory scopes, AccessManager access, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        ArgumentNullException.ThrowIfNull(access);
        ArgumentNullException.ThrowIfNull(time);

        _scopes = scopes;
        _access = access;
        _time = time;
    }

    /// <inheritdoc />
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        using var scope = _scopes.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        using (_access.BeginSystem(EntityFrameworkBffSessionStore<TContext>.SystemScope))
        {
            return context.Set<BffKeyRow>()
                .AsNoTracking()
                .OrderBy(row => row.CreatedAt)
                .Select(row => row.Xml)
                .AsEnumerable()
                .Select(xml => XElement.Parse(xml))
                .ToList();
        }
    }

    /// <inheritdoc />
    public void StoreElement(XElement element, string friendlyName)
    {
        ArgumentNullException.ThrowIfNull(element);

        using var scope = _scopes.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        using (_access.BeginSystem(EntityFrameworkBffSessionStore<TContext>.SystemScope))
        {
            context.Set<BffKeyRow>().Add(new BffKeyRow
            {
                Id = Guid.CreateVersion7(),
                FriendlyName = friendlyName,
                Xml = element.ToString(SaveOptions.DisableFormatting),
                CreatedAt = _time.GetUtcNow(),
            });
            context.SaveChanges();
        }
    }
}
