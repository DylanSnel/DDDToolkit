using System.Collections.Concurrent;
using DTS.DDD.Abstractions.Access;

namespace DTS.DDD.Access;

/// <summary>
/// What says the caller's own value of one type, for a check that knows the type only as a <see cref="Type"/>: the owner
/// of an aggregate, whose type its storage says (<see cref="IAggregateOwners{TId}.OwnerType"/>). One per type, made the
/// first time it is asked for and kept.
/// </summary>
internal abstract class OwnHandle
{
    private static readonly ConcurrentDictionary<Type, OwnHandle?> Handles = new();

    /// <summary>
    /// The handle of <paramref name="type"/>, or <see langword="null"/> for a type no <see cref="IOwnedByCurrentUser{TValue}"/> can
    /// be of: one that is no struct, an enum, a struct that is not <see cref="IEquatable{T}"/> of itself, or a nullable one.
    /// </summary>
    /// <param name="type">The type of the caller's own.</param>
    public static OwnHandle? Of(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return Handles.GetOrAdd(type, static each => each is { IsValueType: true, IsEnum: false }
                && Nullable.GetUnderlyingType(each) is null
                && typeof(IEquatable<>).MakeGenericType(each).IsAssignableFrom(each)
            ? (OwnHandle)Activator.CreateInstance(typeof(OwnHandle<>).MakeGenericType(each))!
            : null);
    }

    /// <summary>Whether something says what the caller's own value of the type is.</summary>
    /// <param name="services">The scope's services, where a handle is registered; <see langword="null"/> for none.</param>
    public abstract bool CanBeAnswered(IServiceProvider? services);

    /// <summary>The caller's own value of the type, boxed, or <see langword="null"/> where it has none.</summary>
    /// <param name="user">Who is calling.</param>
    /// <param name="services">The scope's services, where a handle is registered; <see langword="null"/> for none.</param>
    /// <exception cref="InvalidOperationException">Nothing says what the caller's own value of the type is.</exception>
    public abstract object? Find(ICurrentUser user, IServiceProvider? services);
}

/// <summary>The handle of <typeparamref name="TValue"/>: the <see cref="IOwnedByCurrentUser{TValue}"/> registered for it, or the core's for a <see cref="Guid"/>.</summary>
/// <typeparam name="TValue">The type of the caller's own.</typeparam>
internal sealed class OwnHandle<TValue> : OwnHandle
    where TValue : struct, IEquatable<TValue>
{
    /// <summary>
    /// What says the caller's own <typeparamref name="TValue"/>: the one registered for it, or, for a <see cref="Guid"/>,
    /// the caller's verified identity; <see langword="null"/> where nothing does.
    /// </summary>
    /// <param name="services">The scope's services, where a handle is registered; <see langword="null"/> for none.</param>
    // An id marked [UserId] implements IUserId<TValue>: the handle of CurrentUserIdOf<TValue> answers it.
    private static readonly IOwnedByCurrentUser<TValue>? Fallback =
        typeof(TValue) == typeof(Guid) ? (IOwnedByCurrentUser<TValue>)(object)CurrentUserIdentity.Instance
        : Array.Exists(typeof(TValue).GetInterfaces(), static each => each.IsGenericType && each.GetGenericTypeDefinition() == typeof(IUserId<>))
            ? (IOwnedByCurrentUser<TValue>)typeof(CurrentUserIdOf<>).MakeGenericType(typeof(TValue)).GetProperty("Instance")!.GetValue(null)!
            : null;

    public static IOwnedByCurrentUser<TValue>? In(IServiceProvider? services)
        => (IOwnedByCurrentUser<TValue>?)services?.GetService(typeof(IOwnedByCurrentUser<TValue>)) ?? Fallback;

    /// <inheritdoc />
    public override bool CanBeAnswered(IServiceProvider? services) => In(services) is not null;

    /// <inheritdoc />
    public override object? Find(ICurrentUser user, IServiceProvider? services)
        => (In(services) ?? throw new InvalidOperationException(
                $"Nothing says what the caller's own {WrittenTypeNames.Of(typeof(TValue))} is. Register an IOwnedByCurrentUser<{WrittenTypeNames.Of(typeof(TValue))}> with services.AddOwnedByCurrentUser<{WrittenTypeNames.Of(typeof(TValue))}, THandle>(); a requirement nothing checks lets nobody through."))
            .Find(user);
}
