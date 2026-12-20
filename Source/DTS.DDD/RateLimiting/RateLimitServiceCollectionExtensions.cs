using DTS.DDD.Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DTS.DDD.RateLimiting;

/// <summary>Registers the rate limits of requests.</summary>
public static class RateLimitServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="RateLimitCatalogue"/> with the classes of every <see cref="AddRateLimitCatalogue"/> call and
    /// of <paramref name="classes"/>, the counters (<see cref="RequestRateLimiter"/>), <see cref="ConfiguredTrustedNetworks"/>
    /// as <see cref="ITrustedNetworks"/> unless another is registered, and
    /// <see cref="RateLimitBehavior{TMessage, TResponse}"/>. A behavior registered first runs outermost, so the host
    /// calls this before the modules register their access behaviors. A second call adds only its classes.
    /// <code>
    /// builder.Services.AddRequestRateLimits(typeof(HarborRateLimits));
    /// builder.Services.AddBerthsModule(); // calls AddRateLimitCatalogue(typeof(BerthsRateLimits))
    /// </code>
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="classes">The classes marked <see cref="RateLimitsAttribute"/>, such as the limits of the host.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="classes"/> is null.</exception>
    public static IServiceCollection AddRequestRateLimits(this IServiceCollection services, params Type[] classes)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(classes);

        foreach (var type in classes)
        {
            services.AddRateLimitCatalogue(type);
        }

        if (services.Any(descriptor => descriptor.ServiceType == typeof(RequestRateLimiter)))
        {
            return services;
        }

        services.TryAddSingleton(provider => new RateLimitCatalogue(
            provider.GetServices<RateLimitClass>().Select(registered => registered.Type),
            provider.GetService<IConfiguration>()));
        services.TryAddSingleton<RequestRateLimiter>();
        services.TryAddSingleton<ITrustedNetworks>(provider => new ConfiguredTrustedNetworks(provider.GetService<IConfiguration>()));
        services.AddPipelineBehavior(typeof(RateLimitBehavior<,>));
        return services;
    }

    /// <summary>
    /// Adds the limits of <paramref name="type"/> to <see cref="RateLimitCatalogue"/>. A module calls this in its own
    /// registration for the limits of its requests. The host calls <see cref="AddRequestRateLimits"/>, which counts the
    /// requests. A second call with the same class adds nothing.
    /// <code>
    /// services.AddRateLimitCatalogue(typeof(BerthsRateLimits));
    /// </code>
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="type">A class marked <see cref="RateLimitsAttribute"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="type"/> is null.</exception>
    public static IServiceCollection AddRateLimitCatalogue(this IServiceCollection services, Type type)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(type);

        if (!services.Any(descriptor => descriptor.ImplementationInstance is RateLimitClass registered && registered.Type == type))
        {
            services.AddSingleton(new RateLimitClass(type));
        }

        return services;
    }

    /// <summary>A class of rate limits that <see cref="AddRateLimitCatalogue"/> registered.</summary>
    internal sealed record RateLimitClass(Type Type);
}
