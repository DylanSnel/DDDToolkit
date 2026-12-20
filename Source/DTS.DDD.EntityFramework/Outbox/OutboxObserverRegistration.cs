using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.EntityFramework.Outbox;

/// <summary>
/// One configured <see cref="IOutboxObserver"/>: a type resolved per batch from the scope the outbox processor
/// runs in, a factory, or an instance you already own.
/// </summary>
public sealed class OutboxObserverRegistration
{
    private readonly Type? _observerType;
    private readonly IOutboxObserver? _instance;
    private readonly Func<IServiceProvider, IOutboxObserver>? _create;

    internal OutboxObserverRegistration(Type observerType)
    {
        _observerType = observerType;
        Name = observerType.Name;
    }

    internal OutboxObserverRegistration(IOutboxObserver instance)
    {
        _instance = instance;
        Name = instance.GetType().Name;
    }

    internal OutboxObserverRegistration(string name, Func<IServiceProvider, IOutboxObserver> create)
    {
        _create = create;
        Name = name;
    }

    /// <summary>The observer's type name, used in log messages.</summary>
    public string Name { get; }

    /// <summary>
    /// The observer to call. A registered type is taken from <paramref name="serviceProvider"/> when it is
    /// registered there, and otherwise constructed with its services injected.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="serviceProvider"/> is null.</exception>
    public IOutboxObserver Resolve(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        if (_instance is not null)
        {
            return _instance;
        }

        if (_create is not null)
        {
            return _create(serviceProvider);
        }

        return (IOutboxObserver)ActivatorUtilities.GetServiceOrCreateInstance(serviceProvider, _observerType!);
    }
}
