using DTS.DDD.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>Registration of <see cref="EntityFrameworkBffSessionStore{TContext}"/>.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="EntityFrameworkBffSessionStore{TContext}"/> as the scoped <see cref="IBffSessionStore"/>, over
    /// the <typeparamref name="TContext"/> of the request's scope. <typeparamref name="TContext"/> maps the table with
    /// <c>modelBuilder.AddBffSessions()</c> and runs on Postgres. The call also registers ASP.NET Core Data Protection
    /// with its defaults. Every instance of the application needs the same key ring, so configure where the keys live,
    /// for example <c>services.AddDataProtection().PersistKeysToDbContext&lt;TKeys&gt;()</c>.
    /// <code>
    /// builder.Services.AddBff(...);
    /// builder.Services.AddBffEntityFrameworkStore&lt;AuthContext&gt;();
    /// builder.Services.AddBffEntityFrameworkStore&lt;AuthContext&gt;(store => store.TouchInterval = TimeSpan.FromMinutes(1));
    /// </code>
    /// </summary>
    /// <param name="services">The services.</param>
    /// <param name="configure">Changes the <see cref="BffSessionStoreOptions"/>, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is null.</exception>
    public static IServiceCollection AddBffEntityFrameworkStore<TContext>(this IServiceCollection services, Action<BffSessionStoreOptions>? configure = null)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = services.AddOptions<BffSessionStoreOptions>();
        if (configure is not null)
        {
            options.Configure(configure);
        }

        services.AddDataProtection();
        services.AddCurrentUser();
        services.Replace(ServiceDescriptor.Scoped<IBffSessionStore, EntityFrameworkBffSessionStore<TContext>>());
        return services;
    }
}
