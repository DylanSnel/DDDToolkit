using DTS.DDD.Access;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DTS.DDD.AspNetCore.Bff.EntityFramework;

/// <summary>
/// Registration of <see cref="EntityFrameworkBffSessionStore{TContext}"/> and
/// <see cref="EntityFrameworkBffKeyRepository{TContext}"/>.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers <see cref="EntityFrameworkBffSessionStore{TContext}"/> as the scoped <see cref="IBffSessionStore"/>, over
    /// the <typeparamref name="TContext"/> of the request's scope. <typeparamref name="TContext"/> maps the table with
    /// <c>modelBuilder.AddBffSessions()</c> and runs on Postgres. The call also registers ASP.NET Core Data Protection
    /// with its defaults. Every instance of the application needs the same key ring, so configure where the keys live,
    /// for example in the same context with <c>services.AddDataProtection().PersistKeysToBffTable&lt;TContext&gt;()</c>.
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
        services.AddBffSessionStore<EntityFrameworkBffSessionStore<TContext>>(ServiceLifetime.Scoped);
        return services;
    }

    /// <summary>
    /// Keeps the Data Protection key ring in the table that <c>modelBuilder.AddBffKeys()</c> maps into
    /// <typeparamref name="TContext"/>, through <see cref="EntityFrameworkBffKeyRepository{TContext}"/>. Without it, Data
    /// Protection keeps the keys in a folder of the machine. A container loses that folder at a restart, and every
    /// session of <see cref="EntityFrameworkBffSessionStore{TContext}"/> then fails to decrypt.
    /// <code>
    /// builder.Services.AddDataProtection()
    ///     .SetApplicationName("onsite")
    ///     .PersistKeysToBffTable&lt;AuthContext&gt;();
    /// </code>
    /// The keys are plain XML in the table unless the application also configures a key encryptor, for example
    /// <c>ProtectKeysWithAzureKeyVault</c> or <c>ProtectKeysWithCertificate</c>. Without one, whoever reads the table can
    /// decrypt the sessions. Set the same application name on every instance, because Data Protection isolates key rings
    /// by that name and its default is the content root path.
    /// </summary>
    /// <param name="builder">The Data Protection builder of <c>AddDataProtection()</c>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is null.</exception>
    public static IDataProtectionBuilder PersistKeysToBffTable<TContext>(this IDataProtectionBuilder builder)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddCurrentUser();
        builder.Services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(provider =>
            new ConfigureOptions<KeyManagementOptions>(options => options.XmlRepository = new EntityFrameworkBffKeyRepository<TContext>(
                provider.GetRequiredService<IServiceScopeFactory>(),
                provider.GetRequiredService<AccessManager>(),
                provider.GetService<TimeProvider>() ?? TimeProvider.System)));
        return builder;
    }
}
