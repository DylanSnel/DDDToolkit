using DTS.DDD.Abstractions.Access;

namespace DTS.DDD.Access;

/// <summary>
/// An id that holds the user id of the identity provider. The generator implements it on an id marked
/// <c>[UserId]</c>. <c>[Own]</c>, <c>[OrOwn]</c> and <c>[Owner]</c> read the caller's id through it, so the id needs
/// no <see cref="IOwnedByCurrentUser{TValue}"/> of the application.
/// </summary>
/// <typeparam name="TSelf">The id.</typeparam>
public interface IUserId<TSelf>
    where TSelf : struct, IUserId<TSelf>, IEquatable<TSelf>
{
    /// <summary>
    /// The id of <paramref name="subject"/>, the <c>sub</c> claim of a token. <see langword="null"/> when the text is
    /// no value of the id, such as a <c>sub</c> that is no uuid for an id over a <see cref="Guid"/>.
    /// </summary>
    /// <param name="subject">The <c>sub</c> claim, as <see cref="ICurrentUser.Subject"/> returns it.</param>
    static abstract TSelf? FromSubject(string subject);
}

/// <summary>Reads the caller's id of a type that implements <see cref="IUserId{TSelf}"/>.</summary>
public static class CurrentUserIds
{
    /// <summary>The caller's id, or <see langword="null"/> for system work and for somebody who has not signed in.</summary>
    /// <param name="user">The caller.</param>
    /// <typeparam name="TUserId">The id marked <c>[UserId]</c>.</typeparam>
    public static TUserId? IdOrNullOf<TUserId>(ICurrentUser user)
        where TUserId : struct, IUserId<TUserId>, IEquatable<TUserId>
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.Kind is CurrentUserKind.User && user.Subject is { } subject ? TUserId.FromSubject(subject) : null;
    }

    /// <summary>
    /// The caller's id. Anyone else is refused with <c>access.not-signed-in</c>, as <c>[SignedIn]</c> refuses them.
    /// </summary>
    /// <param name="user">The caller.</param>
    /// <typeparam name="TUserId">The id marked <c>[UserId]</c>.</typeparam>
    /// <exception cref="Results.ErrorException"><c>access.not-signed-in</c> for anyone but a signed-in user.</exception>
    public static TUserId IdOf<TUserId>(ICurrentUser user)
        where TUserId : struct, IUserId<TUserId>, IEquatable<TUserId>
        => IdOrNullOf<TUserId>(user) ?? throw ToolkitRefusals.Refuse(ToolkitRefusals.NotSignedIn).ToException();
}

/// <summary>Answers the caller's own of an id that implements <see cref="IUserId{TSelf}"/>.</summary>
internal sealed class CurrentUserIdOf<TUserId> : IOwnedByCurrentUser<TUserId>
    where TUserId : struct, IUserId<TUserId>, IEquatable<TUserId>
{
    public static CurrentUserIdOf<TUserId> Instance { get; } = new();

    public TUserId? Find(ICurrentUser user) => CurrentUserIds.IdOrNullOf<TUserId>(user);
}
