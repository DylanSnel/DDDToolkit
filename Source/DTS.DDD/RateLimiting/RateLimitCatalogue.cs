using System.Collections.ObjectModel;
using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace DTS.DDD.RateLimiting;

/// <summary>
/// The rate limits of the application, read from the constants of the classes marked
/// <see cref="RateLimitsAttribute"/> that <c>AddRequestRateLimits</c> and <c>AddRateLimitCatalogue</c> name. Configuration changes the numbers of
/// a limit under <c>RateLimits:&lt;name&gt;</c>.
/// </summary>
public sealed class RateLimitCatalogue
{
    /// <summary>The section of configuration that holds the numbers of the limits and the trusted networks.</summary>
    public const string Section = "RateLimits";

    private readonly ReadOnlyDictionary<string, RateLimit> _limits;

    /// <summary>The catalogue of <paramref name="classes"/>, with the numbers that <paramref name="configuration"/> sets.</summary>
    /// <param name="classes">The classes marked <see cref="RateLimitsAttribute"/>.</param>
    /// <param name="configuration">The configuration of the host, or null.</param>
    /// <exception cref="ArgumentException">A class is not marked <see cref="RateLimitsAttribute"/>, or two constants have the same name.</exception>
    /// <exception cref="InvalidOperationException">A constant has no limiter attribute, or a number is out of range.</exception>
    public RateLimitCatalogue(IEnumerable<Type> classes, IConfiguration? configuration = null)
    {
        ArgumentNullException.ThrowIfNull(classes);

        var limits = new Dictionary<string, RateLimit>(StringComparer.Ordinal);
        foreach (var type in classes)
        {
            if (type.GetCustomAttribute<RateLimitsAttribute>() is null)
            {
                throw new ArgumentException($"{type.FullName} is not marked [RateLimits].", nameof(classes));
            }

            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!field.IsLiteral || field.GetRawConstantValue() is not string name)
                {
                    continue;
                }

                var attribute = field.GetCustomAttribute<RateLimitAttribute>()
                    ?? throw new InvalidOperationException($"{type.FullName}.{field.Name} has no [FixedWindow], [SlidingWindow] or [TokenBucket].");

                var section = configuration?.GetSection(Section).GetSection(name);
                var limit = RateLimit.From(name, attribute).Configured(key => section?[key]);
                if (!limits.TryAdd(name, limit))
                {
                    throw new ArgumentException($"Two rate limits are named '{name}'.", nameof(classes));
                }
            }
        }

        _limits = new ReadOnlyDictionary<string, RateLimit>(limits);
    }

    /// <summary>Every limit, by name.</summary>
    public IReadOnlyDictionary<string, RateLimit> Limits => _limits;

    /// <summary>The limit named <paramref name="name"/>.</summary>
    /// <exception cref="InvalidOperationException">The catalogue has no limit of that name.</exception>
    public RateLimit this[string name]
        => _limits.TryGetValue(name, out var limit)
            ? limit
            : throw new InvalidOperationException($"No class registered with AddRequestRateLimits or AddRateLimitCatalogue declares the rate limit '{name}'.");
}
