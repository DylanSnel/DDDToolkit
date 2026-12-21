namespace DTS.DDD.Abstractions.Attributes;

/// <summary>
/// Declares that this assembly is a shared kernel: a project without a module that holds ids and value objects which
/// more than one module stores and shows.
/// <code>
/// [assembly: SharedKernel]
///
/// [EntityId&lt;Guid&gt;, UserId]
/// public readonly partial record struct UserId;
/// </code>
/// <para>
/// The generators of each module that references the assembly write what its types need:
/// <list type="bullet">
///   <item><description><c>Add{Module}Converters()</c> registers an Entity Framework converter for each public id and
///   single value object of the shared kernel.</description></item>
///   <item><description><c>Add{Module}GraphQlRuntimeBindings()</c> binds each of them to its scalar.</description></item>
/// </list>
/// The shared kernel then needs no reference to DTS.DDD.EntityFramework or DTS.DDD.HotChocolate. The contracts
/// project of a module can reference it, and the analyzers of those packages do not reach that project.
/// </para>
/// <para>
/// A type that has a converter or a provider of its own, because the shared kernel references the package, keeps
/// it, and its own registration registers it. An assembly without this attribute and without a module is left
/// alone by the registrations of a module.
/// </para>
/// </summary>
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = false, Inherited = false)]
public sealed class SharedKernelAttribute : Attribute;
