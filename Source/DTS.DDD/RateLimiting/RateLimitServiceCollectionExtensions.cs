using DTS.DDD.Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DTS.DDD.RateLimiting;

/// <summary>Registers the rate limits of requests.</summary>
public static class RateLimitServiceCollectionExtensions
{
    /// <summary>
    /// Registers the limits of <paramref name="classes"/> as <see cref="RateLimitCatalogue"/>, the counters
    /// (<see cref="RequestRateLimiter"/>), <see cref="ConfiguredTrustedNetworks"/> as <see cref="ITrustedNetworks"/>
    /// unless another is registered, and <see cref="RateLimitBehavior{TMessage, TResponse}"/>. A behavior registered
    /// first runs outermost, so call this before the modules register their access behaviors.
    /// <code>
    /// builder.Services.AddRequestRateLimits(typeof(HarborRateLimits));
    /// </code>
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="classes">The classes marked <see cref="RateLimitsAttribute"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="classes"/> is null.</exception>
    public static IServiceCollection AddRequestRateLimits(this IServiceCollection services, params Type[] classes)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(classes);

        Type[] copy = [.. classes];
        services.TryAddSingleton(provider => new RateLimitCatalogue(copy, provider.GetService<IConfiguration>()));
        services.TryAddSingleton<RequestRateLimiter>();
        services.TryAddSingleton<ITrustedNetworks>(provider => new ConfiguredTrustedNetworks(provider.GetService<IConfiguration>()));
        services.AddPipelineBehavior(typeof(RateLimitBehavior<,>));
        return services;
    }
}
