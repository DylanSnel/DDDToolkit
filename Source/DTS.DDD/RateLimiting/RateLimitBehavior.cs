using System.Reflection;
using DTS.DDD.Abstractions.Access;
using DTS.DDD.Mediator;
using DTS.DDD.Access;

namespace DTS.DDD.RateLimiting;

/// <summary>
/// Takes one permit of the limit that <see cref="RateLimitedAttribute"/> names on the message, before the handler
/// runs. A message without the attribute passes. System work takes no permit. A caller without a permit gets the
/// refusal <see cref="ToolkitRefusals.RateLimited"/> with the argument <c>RetryAfter</c> in whole seconds.
/// <c>AddRequestRateLimits</c> registers the behavior.
/// </summary>
/// <typeparam name="TMessage">The message.</typeparam>
/// <typeparam name="TResponse">What the handler answers with.</typeparam>
public sealed class RateLimitBehavior<TMessage, TResponse>(RequestRateLimiter limiter, ICurrentUser user, IClientAddress? address = null, ITrustedNetworks? trusted = null)
    : IPipelineBehavior<TMessage, TResponse>
    where TMessage : notnull, IMessage
{
    private static readonly string? Limit = typeof(TMessage).GetCustomAttribute<RateLimitedAttribute>()?.Limit;

    /// <inheritdoc />
    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(next);

        if (Limit is null)
        {
            return next(message, cancellationToken);
        }

        CallerPartition partition;
        switch (user.Kind)
        {
            case CurrentUserKind.User when user.IdOrNull is { } id:
                partition = CallerPartition.OfUser(id.ToString());
                break;
            case CurrentUserKind.User or CurrentUserKind.Anonymous:
                partition = CallerPartition.OfAddress(address?.AddressOrNull, trusted);
                break;
            default:
                return next(message, cancellationToken);
        }

        if (limiter.TryAcquire(Limit, partition) is { } retryAfter)
        {
            var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
            throw ToolkitRefusals.Refuse(ToolkitRefusals.RateLimited, ("RetryAfter", seconds)).ToException();
        }

        return next(message, cancellationToken);
    }
}
