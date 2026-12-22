namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Says that this assembly is a bridge from its own module into the named module. The bridge may name every type of
/// the named module, also the types that the module does not publish, and DDD00022 stays silent for them. Only
/// means something in an assembly that is a module. Write one attribute per module that the bridge spans.
/// <code>
/// [assembly: Module("Ordering")]
/// [assembly: ModuleBridge("Shipping")]
/// </code>
/// <para>
/// A bridge holds code of its own module that runs in the host of another module. For example, Ordering keeps the
/// handlers that turn its events into shipments in an <c>Ordering.Shipping</c> project. That project reads the
/// tables of Shipping through Shipping's own context, and the host loads it only when it loads both modules. No
/// project of either module references the bridge. Only the host and the tests reference it.
/// </para>
/// </summary>
/// <remarks>
/// The bridge stays a project of its own module. Its error codes, its event names and its generated code carry the
/// name of that module, and other modules see its types as types of that module. DDD00023 still reports an entity of
/// the bridge that stores an entity of the named module.
/// <para>
/// The attribute changes one rule for one assembly. The named module keeps its boundary against every other
/// module, and the bridge keeps the boundary of every module that it does not name.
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
