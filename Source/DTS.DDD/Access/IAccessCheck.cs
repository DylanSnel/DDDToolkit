namespace DTS.DDD.Access;

/// <summary>
/// Decides the access requirements of one package or module. A package has a check for the requirements that it adds, and a
/// module writes a check for its own requirements. A module registers a check for its request interface with
/// <see cref="AccessCheckServiceCollectionExtensions.AddAccessCheck{TRequests, TCheck}"/>.
/// <see cref="AccessChecks{TRequests}"/> calls the check before a handler runs.
/// </summary>
/// <remarks>
/// <see cref="AccessChecks{TRequests}"/> calls a check in two steps. <see cref="Decides"/> returns whether the check decides the
/// requirement, and looks only at the requirement. <see cref="RequireAsync"/> then checks the caller, and may read from the
/// database.
/// <para>
/// <see cref="RequireAsync"/> lets the caller through when the method returns. <see cref="RequireAsync"/> refuses the caller
/// with an <see cref="Results.ErrorException"/>, which has the refusal code of the module that owns the request. A <c>switch</c> over
/// the requirements that <see cref="Decides"/> accepts ends in <c>default: throw</c>. A requirement that somebody adds later
/// without a branch is then refused.
/// </para>
/// <para>
/// A check keeps the data that it read, and that the handler needs, in <see cref="Checked{T}"/>. The handler then uses the
/// data that the check read.
/// </para>
/// </remarks>
public interface IAccessCheck
{
    /// <summary>
    /// Whether this check decides <paramref name="requirement"/>. The method reads no data and refuses nobody. The access check
    /// calls the method for every requirement of the requests that the check is registered for. A test calls the method to
    /// find a requirement of a module that no check decides.
    /// </summary>
    /// <param name="requirement">A requirement of a request.</param>
    bool Decides(AccessRequirement requirement);

    /// <summary>
    /// Checks the caller against <paramref name="requirement"/>. The method returns when the caller meets the requirement, and
    /// throws when the caller does not. The access check calls the method only for a requirement for which
    /// <see cref="Decides"/> returned <see langword="true"/>.
    /// </summary>
    /// <param name="requirement">The requirement of the request.</param>
    /// <param name="request">The request that the handler gets. A check that keeps data for the handler keeps the data under this request.</param>
    /// <param name="cancellationToken">Cancels the queries of the check.</param>
    /// <exception cref="Results.ErrorException">The caller does not meet the requirement.</exception>
    ValueTask RequireAsync(AccessRequirement requirement, IRequireAccess request, CancellationToken cancellationToken);
}
