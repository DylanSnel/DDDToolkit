namespace DTS.DDD.Access;

/// <summary>
/// The class of action of a permission. The class names what the holder may do, for example read or approve. A licence of a kind of seat
/// in DTS Pro lists the classes that the licence allows.
/// <code>
/// [On&lt;Project&gt;(Action = PermissionAction.Work, Kinds = [SeatKinds.InOrganization, HarborSeatKinds.Stakeholder])]
/// public const string EditInspections = "inspections.edit";
/// </code>
/// </summary>
public enum PermissionAction
{
    /// <summary>The permission states no class. A licence allows no permission without a class.</summary>
    None = 0,

    /// <summary>Read, such as <c>projects.view</c>. Every licence allows this class.</summary>
    View = 1,

    /// <summary>Approve or reject the work of somebody else, such as <c>projects.approve</c>.</summary>
    Approve = 2,

    /// <summary>Make and change work, such as <c>inspections.edit</c>.</summary>
    Work = 3,

    /// <summary>Change settings, members or roles, such as <c>projects.members.manage</c>.</summary>
    Manage = 4,
}
