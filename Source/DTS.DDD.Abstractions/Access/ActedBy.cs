namespace DTS.DDD.Abstractions.Access;

/// <summary>
/// Who is acting, for a record that keeps it: a kind, an id whose meaning the kind gives, and the scope of the work. An event log
/// writes one on every row, so a row says who did what it records and not only that it happened.
/// <para>
/// It is three plain strings on purpose. The toolkit's own kinds are <see cref="ActedByKinds"/>; a package that
/// knows more about its callers adds kinds of its own, and a record written today is still readable when the
/// kinds have grown.
/// </para>
/// </summary>
/// <param name="Kind">What kind of actor it is: one of <see cref="ActedByKinds"/>, or a kind a package adds.</param>
/// <param name="Id">
/// Which actor of that kind, such as a user's id. <see langword="null"/> where the kind has nobody to tell apart, as
/// the system and an anonymous caller.
/// </param>
/// <param name="Scope">
/// The scope the work runs in, such as <c>projects</c> for work begun with <c>BeginSystemIn("projects")</c>.
/// <see langword="null"/> for a signed-in user, an anonymous caller and system work without a scope.
/// </param>
public readonly record struct ActedBy(string Kind, string? Id, string? Scope = null)
{
    /// <summary>
    /// Who <paramref name="user"/> is, as a record keeps it: a signed-in user by its id, scoped system work as the
    /// system with its scope, system work without a scope as the system, and a caller who has not signed in as
    /// anonymous. A user whose token names somebody by something else than a <see cref="Guid"/> is kept by the
    /// token's <c>sub</c> claim.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="user"/> is null.</exception>
    public static ActedBy From(CurrentUserSnapshot user)
    {
        if (user is null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        return user.Kind switch
        {
            // A sub that is no uuid, such as auth0|ada, is kept as written. Id is only its name-based uuid.
            CurrentUserKind.User => new(ActedByKinds.User, user.Subject is { } subject && !Guid.TryParse(subject, out _) ? subject : user.Id?.ToString("D")),
            CurrentUserKind.SystemIn => new(ActedByKinds.System, null, user.SystemScope),
            CurrentUserKind.System => new(ActedByKinds.System, null),
            _ => new(ActedByKinds.Anonymous, null),
        };
    }
}

/// <summary>
/// The kinds of actor the toolkit itself writes. A package adds kinds of its own next to them, for callers
/// only it can tell apart.
/// </summary>
public static class ActedByKinds
{
    /// <summary>A signed-in user; the id is the user's.</summary>
    public const string User = "user";

    /// <summary>The application itself; there is no id, and the scope is the one its work runs in, or nothing outside any.</summary>
    public const string System = "system";

    /// <summary>A caller who did not sign in; there is no id.</summary>
    public const string Anonymous = "anonymous";
}
