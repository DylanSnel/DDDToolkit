namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Sets the name that the generic errors of <c>DTS.DDD.Results</c> use for a type, such as <c>NotFound&lt;T&gt;</c>.
/// <code>
/// [ErrorName("grant")]
/// public sealed class RoleGrant : Entity&lt;RoleGrantId&gt; { ... }
///
/// new NotFound&lt;RoleGrant&gt;(id)   // code: billing.grant-not-found in the module Billing
/// </code>
/// <para>
/// Without the attribute the name is the type's name in kebab case, without the suffix <c>Aggregate</c>:
/// <c>SeatAggregate</c> gives <c>seat</c>, <c>TenantDomain</c> gives <c>tenant-domain</c>. The prefix is the prefix of
/// the module of the type's assembly, see <see cref="ModuleAttribute.ErrorPrefix"/>.
/// </para>
/// <para>
/// A derived class inherits the attribute. An application class that derives from a base class of a package keeps the
/// package's name and prefix: with <c>[ErrorName("seat", Prefix = "tenancy")]</c> on the base class,
/// <c>new NotFound&lt;Seat&gt;()</c> has the code <c>tenancy.seat-not-found</c> in every application. The derived class
/// sets its own attribute to change this.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, AllowMultiple = false, Inherited = true)]
public sealed class ErrorNameAttribute : Attribute
{
    /// <param name="name">The name in kebab case, such as <c>grant</c>.</param>
    /// <exception cref="ArgumentException">The name is empty or white space.</exception>
    public ErrorNameAttribute(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("An error name cannot be empty.", nameof(name));
        }

        Name = name;
    }

    /// <summary>The name in kebab case.</summary>
    public string Name { get; }

    /// <summary>
    /// The prefix of the codes, such as <c>tenancy</c>. The default is <see langword="null"/>, and the prefix of the
    /// module of the type's assembly is used. Set it for a type in a package that is no module, so its codes keep the
    /// package's prefix in every application.
    /// </summary>
    public string? Prefix { get; init; }
}
