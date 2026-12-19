namespace DTS.DDD.Analyzers.Tests.Generation;

/// <summary>
/// A package whose classes take the classes of another package's templates, such as a package of DataLoaders over
/// Tenancy, which only a module's application project references. The domain project that declares the classes does
/// not see the package, so its class is written into the lowest project of the module that references it.
/// </summary>
public partial class TemplateFacadeTests
{
    /// <summary>The package with the template, as Tenancy is.</summary>
    private const string AccountsPackage =
        """
        using System;
        using DTS.DDD.Abstractions.Attributes;
        using DTS.DDD.Abstractions.Interfaces;

        namespace Acme.Billing;

        [AggregateRootBase]
        public abstract partial class AccountAggregate<TAccountId>
            where TAccountId : IEntityId, IEquatable<TAccountId>
        {
            protected AccountAggregate(TAccountId id) : base(id) { }
        }

        [AggregateRootTemplate(typeof(AccountAggregate<>))]
        [AttributeUsage(AttributeTargets.Class, Inherited = false)]
        public sealed class AccountAttribute<TAccountId> : Attribute;
        """;

    /// <summary>A second package over the first, as a package of DataLoaders is over Tenancy.</summary>
    private const string LoadersPackage =
        """
        using System;
        using DTS.DDD.Abstractions.Attributes;
        using DTS.DDD.Abstractions.Interfaces;
        using Acme.Billing;

        [assembly: TemplateFacade(typeof(Acme.Billing.Loaders.AccountByIdLoader<,>))]

        namespace Acme.Billing.Loaders;

        public class AccountByIdLoader<
            [TemplateType(typeof(AccountAttribute<>), Take = TemplateArgumentKind.Type)] TAccount,
            [TemplateType(typeof(AccountAttribute<>))] TAccountId>
            where TAccount : AccountAggregate<TAccountId>
            where TAccountId : struct, IEntityId, IEquatable<TAccountId>
        {
            public AccountByIdLoader(IServiceProvider services) { }
        }
        """;

    private const string AccountsDomain =
        """
        using System;
        using DTS.DDD.Abstractions.Attributes;
        using Acme.Billing;

        namespace Shop.Billing;

        [EntityId<Guid>]
        public readonly partial record struct AccountId;

        [Account<AccountId>]
        public sealed partial class Account
        {
            public Account(AccountId id) : base(id) { }
        }
        """;

    private const string LoaderUser =
        """
        namespace Shop.Billing.Application;

        public sealed class GetAccountHandler(AccountByIdLoader accounts)
        {
            public AccountByIdLoader Accounts => accounts;
        }
        """;

    [Fact]
    public void A_package_the_domain_project_does_not_reference_gets_its_class_in_the_application_project_of_the_module()
    {
        var result = GeneratorTestHost.Create(LoaderUser, "GetAccount.cs")
            .WithReferencedAssembly(AccountsPackage, "Acme.Billing")
            .WithReferencedProject("Shop.Billing.Domain", project => project
                .WithSource(AccountsDomain, "Account.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithReferencedAssembly(LoadersPackage, "Acme.Billing.Loaders")
            .WithSource(ModuleAttribute("Billing"), "Module.cs")
            .RunCore();

        result.ShouldCompile();
        result.ShouldContain("AccountByIdLoader.TemplateFacade",
            "public sealed class AccountByIdLoader : global::Acme.Billing.Loaders.AccountByIdLoader<global::Shop.Billing.Account, global::Shop.Billing.AccountId>");
        result.ReportedDiagnostics.Should().BeEmpty();
    }

    [Fact]
    public void A_project_above_the_one_that_got_the_class_gets_no_second_one()
    {
        var result = GeneratorTestHost.Create(LoaderUser.Replace("Application", "Infrastructure"), "UsesIt.cs")
            .WithReferencedAssembly(AccountsPackage, "Acme.Billing")
            .WithReferencedProject("Shop.Billing.Domain", project => project
                .WithSource(AccountsDomain, "Account.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithReferencedAssembly(LoadersPackage, "Acme.Billing.Loaders")
            .WithReferencedProject("Shop.Billing.Application", project => project
                .WithSource(LoaderUser, "GetAccount.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithSource(ModuleAttribute("Billing"), "Module.cs")
            .RunCore();

        result.ShouldCompile();
        result.HintNames.Should().NotContain("AccountByIdLoader.TemplateFacade", "the application project below has it");
        result.ReportedDiagnostics.Should().BeEmpty();
    }

    [Fact]
    public void A_project_of_another_module_gets_no_class_over_the_classes_of_this_module()
    {
        var result = GeneratorTestHost.Create("namespace Shop.Sales; public static class Nothing;", "Nothing.cs")
            .WithReferencedAssembly(AccountsPackage, "Acme.Billing")
            .WithReferencedProject("Shop.Billing.Domain", project => project
                .WithSource(AccountsDomain, "Account.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithReferencedAssembly(LoadersPackage, "Acme.Billing.Loaders")
            .WithSource(ModuleAttribute("Sales"), "Module.cs")
            .RunCore();

        result.ShouldCompile();
        result.HintNames.Should().NotContain("AccountByIdLoader.TemplateFacade");
        result.ReportedDiagnostics.Should().BeEmpty();
    }

    /// <summary>The package with the template and an interface over it, as Tenancy is with <c>ITenancyRepositories</c>.</summary>
    private static readonly string AccountsPackageWithStore = AccountsPackage.Replace(
        "namespace Acme.Billing;",
        "[assembly: TemplateFacade(typeof(Acme.Billing.IAccountStore<,>))]\n[assembly: TemplateFacade(typeof(Acme.Billing.AccountService<,>))]\n\nnamespace Acme.Billing;\n\n"
        + "public interface IAccountStore<[TemplateType(typeof(AccountAttribute<>), Take = TemplateArgumentKind.Type)] TAccount, [TemplateType(typeof(AccountAttribute<>))] TAccountId>\n"
        + "    where TAccount : AccountAggregate<TAccountId>\n"
        + "    where TAccountId : struct, IEntityId, IEquatable<TAccountId>;\n\n"
        + "public class AccountService<[TemplateType(typeof(AccountAttribute<>), Take = TemplateArgumentKind.Type)] TAccount, [TemplateType(typeof(AccountAttribute<>))] TAccountId>\n"
        + "    where TAccount : AccountAggregate<TAccountId>\n"
        + "    where TAccountId : struct, IEntityId, IEquatable<TAccountId>\n"
        + "{\n    public AccountService(IServiceProvider services) { }\n}");

    [Fact]
    public void A_project_above_the_domain_and_the_application_project_gets_one_alias_of_an_interface()
    {
        // The domain project got the service's class and the application project got the loader's class. Each closes
        // AccountStore over the module's classes. Both aliases are the same closed type, so the project above writes it once.
        var result = GeneratorTestHost.Create("namespace Shop.Billing.Api; public sealed class UsesIt(AccountStore store) { public AccountStore Store => store; }", "UsesIt.cs")
            .WithReferencedAssembly(AccountsPackageWithStore, "Acme.Billing")
            .WithReferencedProject("Shop.Billing.Domain", project => project
                .WithSource(AccountsDomain, "Account.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithReferencedAssembly(LoadersPackage, "Acme.Billing.Loaders")
            .WithReferencedProject("Shop.Billing.Application", project => project
                .WithSource(LoaderUser, "GetAccount.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithSource(ModuleAttribute("Billing"), "Module.cs")
            .RunCore();

        result.ShouldCompile();
        result.ShouldContain("AccountStore.TemplateAlias", "global using AccountStore = global::Acme.Billing.IAccountStore<global::Shop.Billing.Account, global::Shop.Billing.AccountId>;");
        result.ReportedDiagnostics.Should().BeEmpty();
    }

    /// <summary>The package of loaders with an interface per loader, as DTS Pro's DataLoaders have.</summary>
    private static readonly string LoadersPackageWithInterface = LoadersPackage
        .Replace("[assembly: TemplateFacade(typeof(Acme.Billing.Loaders.AccountByIdLoader<,>))]",
            "[assembly: TemplateFacade(typeof(Acme.Billing.Loaders.AccountByIdLoader<,>))]\n[assembly: TemplateFacade(typeof(Acme.Billing.Loaders.IAccountByIdLoader<,>))]")
        .Replace("public class AccountByIdLoader<",
            "public interface IAccountByIdLoader<[TemplateType(typeof(AccountAttribute<>))] TAccountId, [TemplateType(typeof(AccountAttribute<>), Take = TemplateArgumentKind.Type)] TAccount>\n"
            + "    where TAccountId : struct, IEntityId, IEquatable<TAccountId>;\n\n"
            + "public class AccountByIdLoader<");

    [Fact]
    public void An_interface_beside_a_class_of_the_name_without_its_I_keeps_the_I_in_the_application_project()
    {
        var user = "namespace Shop.Billing.Application;\n\npublic sealed class GetAccountHandler(IAccountByIdLoader accounts, AccountByIdLoader loader)\n{\n    public IAccountByIdLoader Accounts => accounts;\n    public AccountByIdLoader Loader => loader;\n}\n";
        var result = GeneratorTestHost.Create(user, "GetAccount.cs")
            .WithReferencedAssembly(AccountsPackageWithStore, "Acme.Billing")
            .WithReferencedProject("Shop.Billing.Domain", project => project
                .WithSource(AccountsDomain, "Account.cs")
                .WithSource(ModuleAttribute("Billing"), "Module.cs"))
            .WithReferencedAssembly(LoadersPackageWithInterface, "Acme.Billing.Loaders")
            .WithSource(ModuleAttribute("Billing"), "Module.cs")
            .RunCore();

        result.ShouldCompile();
        result.ShouldContain("IAccountByIdLoader.TemplateAlias",
            "global using IAccountByIdLoader = global::Acme.Billing.Loaders.IAccountByIdLoader<global::Shop.Billing.AccountId, global::Shop.Billing.Account>;");
        result.ReportedDiagnostics.Should().BeEmpty();
    }
}
