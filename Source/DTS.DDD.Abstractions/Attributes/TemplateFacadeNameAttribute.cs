namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Gives a class the generator writes for a package, the template facade the package asks for with
/// <see cref="TemplateFacadeAttribute"/>, a name of the application's own, in the project that declares the classes it
/// is closed over. Put it beside the module's other declarations, <c>[assembly: Module]</c> or a package's switch; it
/// is in <c>DTS.DDD.Abstractions.Attributes</c>, as <c>[assembly: Module]</c> is:
/// <code>
/// using DTS.DDD.Abstractions.Attributes;
///
/// [assembly: TemplateFacadeName("SeatService", "CustomersSeatService")]
/// </code>
/// and the class the generator writes there is <c>CustomersSeatService</c> instead of <c>SeatService</c>, the name of
/// the package's generic class it is called after otherwise. Every project above it takes the class by that name,
/// <c>CustomersSeatService</c>, and writes nothing. A package that asks for several classes, as Tenancy does, gets one
/// line per class to name. An alias of a package's interface is named the same way, by its name without the leading
/// <c>I</c>: <c>[assembly: TemplateFacadeName("TenancyRepositories", "CustomersTenancyRepositories")]</c>, which every project above
/// that writes the alias reads.
/// <para>
/// <b>When.</b> Rarely: the package's name is the one its documentation uses. Two modules of one application that
/// each declare a package's classes get two classes of that name, which meet in every project that sees both, the
/// host first; the toolkit says so, DDD00075, with this line for one of the modules, written out. A name of your own
/// that reads better in your code is just as welcome.
/// </para>
/// <para>
/// <b>Where.</b> A line for a class goes in the project that declares the classes, because the generator writes the class
/// there. The projects above take the name through the reference. A module can split its classes over two projects. The
/// project that writes the class then reads the line in either project. A line for the alias of an interface, in any project
/// of the module, names the alias in that project and in every project above it.
/// </para>
/// <para>
/// The generator reports DDD00076 at a line that changes nothing. Such a line names no class that the project gets, or names a
/// class that an earlier line names already. A line also changes nothing when no class can have the name, or when a namespace
/// or a type in the global namespace has the name, for example the root namespace of the module.
/// </para>
/// </summary>
/// <param name="facade">
/// The class to name, as the package calls it: the name of its generic class without the type parameters,
/// <c>"SeatService"</c>. Where two packages' classes of one name meet in the project, the one with its namespace,
/// <c>"DTS.Tenancy.Services.SeatService"</c>, tells them apart.
/// </param>
/// <param name="name">The name the class gets: a name a class can have, in the global namespace, that no namespace or type there has.</param>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true, Inherited = false)]
public sealed class TemplateFacadeNameAttribute(string facade, string name) : Attribute
{
    /// <summary>The class to name, as the package calls it: its generic class's name, without the type parameters.</summary>
    public string Facade { get; } = facade;

    /// <summary>The name the class gets.</summary>
    public string Name { get; } = name;
}
