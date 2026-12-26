using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DTS.DDD.Storage.Supabase;

/// <summary>
/// Registers <see cref="SupabaseStorage"/> as a singleton, and as the <see cref="IObjectStorage"/> behind a
/// <see cref="TracedObjectStorage"/>.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers a <see cref="SupabaseStorage"/> for the project that <paramref name="options"/> names. The address and
    /// the key are checked now, so a wrong setting fails at start-up.
    /// </summary>
    /// <param name="services">The application's services.</param>
    /// <param name="options">Where Storage answers. Read now.</param>
    /// <param name="secretKey">The project's secret key, from the host's secret store.</param>
    /// <param name="handler">What sends the requests, for a proxy or a test. It stays the caller's to dispose.</param>
    /// <exception cref="ArgumentException">The address, the key or the handler is refused.</exception>
    public static IServiceCollection AddSupabaseStorage(this IServiceCollection services, SupabaseStorageOptions options, string secretKey, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        var storage = new SupabaseStorage(options, secretKey, handler);
        services.Replace(ServiceDescriptor.Singleton(storage));
        services.Replace(ServiceDescriptor.Singleton<IObjectStorage>(new TracedObjectStorage(storage)));
        return services;
    }
}
