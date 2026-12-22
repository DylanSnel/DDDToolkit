namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Declares this assembly a bridge from its module into the named module. The bridge may name every type of
/// the named module, also the types that the module does not publish. DDD00022 reports none of these types in the bridge. The attribute
/// has no effect in an assembly that declares no module. Write one attribute per module that the bridge spans.
/// <code>
/// [assembly: Module("Ordering")]
/// [assembly: ModuleBridge("Shipping")]
/// </code>
/// <para>
/// A bridge holds code of its own module that runs in the host of another module. For example, the webshop sample
/// keeps the endpoint <c>/orders/{order}/shipments</c> of Ordering in the project <c>Examples.Webshop.Ordering.Shipping</c>.
/// That project reads the table of Shipping through <c>ShippingContext</c>, and the host maps the endpoint only when it
/// runs both modules. No
/// project of either module references the bridge. Only the host references the bridge.
/// </para>
/// </summary>
/// <remarks>
/// The bridge stays a project of its module. The refusal codes, the event names and the generated code of the bridge
/// carry the name of the module of the bridge. In another module, the module analyzers treat the types of the bridge as types of
/// the module of the bridge, such as Ordering. DDD00023 still reports an entity of the bridge that stores an entity of the named module.
/// <para>
/// DDD00022 still reports an unpublished type of the named module in every other assembly. In the bridge, DDD00022
/// still reports an unpublished type of every module that the bridge does not name.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
public sealed class ModuleBridgeAttribute : Attribute
{
    /// <summary>Declares a bridge into <paramref name="module"/>.</summary>
    /// <param name="module">The name of the module that the bridge spans, as its <c>[assembly: Module]</c> or <c>DDD_Module</c> gives it.</param>
    public ModuleBridgeAttribute(string module)
    {
        Module = module;
    }

    /// <summary>The name of the module that the bridge spans.</summary>
    public string Module { get; }
}
