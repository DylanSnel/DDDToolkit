namespace DTS.DDD.Access;

/// <summary>
/// What every level of a permission derives from: the attribute on a constant of a <see cref="PermissionsAttribute"/>
/// class that says where the permission is asked. A package ships its levels, Tenancy <c>[AtTenant]</c> and
/// <c>[AtUnit]</c>, Membership <c>[On&lt;TResource&gt;]</c>, and the settings every level has are these: what the
/// permission is for, which permissions come with it, and whether it is retired.
/// </summary>
/// <remarks>
/// A permission carries at least one level. Tenancy's two may stand together, for a permission asked for the whole tenant
/// and at a unit alike; a permission on a resource is asked there and nowhere else. The settings are read off the
/// first level that says them, so say each once.
/// </remarks>
public abstract class PermissionLevelAttribute : Attribute
{
    /// <summary>
    /// What holding the permission lets somebody do, for the screens that put permissions into roles:
    /// <c>[On&lt;Board&gt;(Description = "See a board and who is on it")]</c>. Said here, it is where a reader of the
    /// class sees it, and it wins over a <c>&lt;summary&gt;</c> the constant has as well.
    /// <para>
    /// Left out, the constant's <c>&lt;summary&gt;</c> is the description, read from the comment above it whether the
    /// project writes a documentation file or not. A permission with neither, which a screen would show as a bare
    /// name, is DDD00099, a warning; a retired one is shown nowhere and needs none.
    /// </para>
    /// <para>
    /// It is the English text, and the fallback: a reader in another language gets what the application's
    /// translations hold under the permission's name, in a resx it adds to its failure localizer, as refusal texts
    /// are translated (<c>IFailureLocalizer.Text(permission, description)</c>), whichever of the two said it.
    /// </para>
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// The permissions that come with this permission. For example, the permission that edits a board comes with the permission
    /// that reads the board. A role that holds this permission also holds the listed permissions, at every place where the role
    /// holds this permission. The list is empty by default.
    /// <para>
    /// In the catalogue of Tenancy, a permission in this list can imply other permissions. A role that holds this permission also
    /// holds those implied permissions. In the rules of Membership, a permission in this list implies no other permission.
    /// </para>
    /// <para>
    /// A role with only this permission can also do what the implied permissions allow. A screen that lists the permissions of a
    /// role shows the implied permissions too.
    /// </para>
    /// </summary>
    public string[]? Implies { get; set; }

    /// <summary>
    /// Whether the permission is retired: known, so a role that holds it keeps it and no stored right breaks, but
    /// holding nowhere, and given to no role again. A permission is retired and never deleted. <see langword="false"/>
    /// unless said.
    /// </summary>
    public bool Retired { get; set; }
}
