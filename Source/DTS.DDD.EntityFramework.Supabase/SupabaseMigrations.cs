using System.Text;
using System.Text.RegularExpressions;
using DTS.DDD.EntityFramework.Postgres;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;

namespace DTS.DDD.EntityFramework.Supabase;

/// <summary>
/// Turns a context's Entity Framework migrations into the SQL files the Supabase CLI applies, so that
/// <c>supabase db push</c>, <c>supabase db reset</c> and Supabase branching run the same schema changes
/// <c>dotnet ef database update</c> would.
/// <code>
/// // Write a file for every migration that does not have one yet.
/// SupabaseMigrations.Export(context, "supabase/migrations");
///
/// // In a test: fail when a migration was added and not exported.
/// SupabaseMigrations.EnsureInSync(context, "supabase/migrations");
/// </code>
/// <para>
/// Usually the build calls this for you: mark the context <see cref="SupabaseMigrationsAttribute"/>
/// and set <c>SupabaseMigrationsExport</c> in the project that references the modules. Call it yourself
/// from a test or a tool of your own.
/// </para>
/// <para>
/// One migration becomes one file, named after the migration id and the module. Entity Framework ids start with a
/// <c>yyyyMMddHHmmss</c> timestamp, which is exactly the version Supabase reads from a file name, so
/// both histories sort the same way and a migration written with <c>supabase migration new</c> slots in
/// between them by date.
/// </para>
/// <para>
/// Each file is the script <c>dotnet ef migrations script</c> writes for that one step, with three
/// differences. It has no <c>START TRANSACTION</c> or <c>COMMIT</c>: the CLI already runs a file and
/// its own history row in one implicit transaction, and statements that cannot run in one, such as
/// <c>CREATE INDEX CONCURRENTLY</c>, are run on their own by the CLI. It turns on row level security
/// for new tables in exposed schemas; see <see cref="SupabaseMigrationOptions.RowLevelSecuritySchemas"/>.
/// And it starts with a comment naming the migration and its context, which is how an orphaned file is
/// recognised.
/// </para>
/// <para>
/// Several contexts can export into one directory, which is the usual shape for a modular monolith on
/// one Supabase project: each module's migrations, in its own schema, in one history. A context only
/// ever reports its own files as orphaned, and two migrations that share a timestamp are reported as
/// <see cref="SupabaseMigrationStatus.VersionTaken"/> rather than written. Where the options name the role the
/// application logs in as, <see cref="SupabaseMigrationOptions.LoginRole"/>, the export of the sources also
/// writes the migration that makes it, after every module's files.
/// </para>
/// <para>
/// The <c>__EFMigrationsHistory</c> insert stays in. After Supabase applies a file, Entity Framework
/// agrees that the migration is applied, so <c>GetPendingMigrations()</c> and <c>migrations list</c>
/// keep telling the truth. Let one of the two apply migrations, though, not both: Supabase does not
/// read Entity Framework's history, so a migration the application applied itself would be applied a
/// second time by the CLI.
/// </para>
/// <para>
/// Nothing here connects to a database. The context needs the Npgsql provider, because the SQL is
/// Postgres SQL, but a connection string that points nowhere is enough.
/// </para>
/// </summary>
public static partial class SupabaseMigrations
{
    /// <summary>Where the Supabase CLI looks for migrations, relative to the project root.</summary>
    public const string DefaultDirectory = "supabase/migrations";

    /// <summary>The provider whose SQL Supabase can run.</summary>
    public const string NpgsqlProviderName = "Npgsql.EntityFrameworkCore.PostgreSQL";

    /// <summary>
    /// The start-up check <c>AddSupabaseMigrations</c> brings, by the name a host turns it off with
    /// (<c>services.SkipStartupCheck(...)</c>): every registered context has every one of its migrations applied
    /// (<c>EnsureSupabaseMigrationsAppliedAsync</c>). It runs in the stage of the migrations, after the login role
    /// was found to be able to switch to the system role, which it asks as, and before the checks of the
    /// database's policies and functions, which a missing migration would leave missing too.
    /// </summary>
    public const string AppliedCheck = "supabase.migrations-applied";

    // The first line of every exported file. It names the context as well as the migration, because
    // several contexts can export into one directory, and a file belongs to exactly one of them.
    private static readonly Regex Header = new(
        @"^-- Exported by DDDToolkit from the Entity Framework migration (?<id>\S+) of (?<context>\S+)\.$",
        RegexOptions.CultureInvariant);

    // The first line of every file of row access rules, naming the context whose rules it holds.
    private static readonly Regex AccessHeader = new(
        @"^-- Written by DDDToolkit from the row access rules of (?<context>\S+)\.$",
        RegexOptions.CultureInvariant);

    // What a migration of a module with rules starts with: its rules come off, and the next access file puts them back.
    private const string AccessDropNote = "-- This module's row access rules come off before its schema changes, which a policy could stand in";

    private static readonly Regex AccessDropBlock = new(
        Regex.Escape(AccessDropNote) + @".*?\$ddd\$;\n\n",
        RegexOptions.CultureInvariant | RegexOptions.Singleline);

    // What a function returns, after its parameters: the type, up to the first of the function's options or the
    // end of the line.
    private static readonly Regex ReturnsClause = new(
        @"^\s+RETURNS\s+(?<type>.+?)(?=\s+(LANGUAGE|AS|SET|SECURITY|EXTERNAL|STABLE|IMMUTABLE|VOLATILE|STRICT|CALLED|RETURNS|COST|ROWS|PARALLEL|LEAKPROOF|NOT|WINDOW|SUPPORT|TRANSFORM|BEGIN)\b|\s*$)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex MigrationIdPattern = new(@"^[0-9]{14}_.+$", RegexOptions.CultureInvariant);

    // The Supabase CLI's own pattern for a migration file name.
    private static readonly Regex MigrationFilePattern = new(@"^([0-9]+)_(.*)\.sql$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The module name a context's files carry, as in <c>20260922120000_AddOrders.ordering.ddd.sql</c>:
    /// the name its assembly declares with <c>[assembly: Module("Ordering")]</c>, or else the context's
    /// name without a trailing <c>Context</c>; in lower case, with anything but letters and digits turned
    /// into a dash.
    /// <para>
    /// Code the build generates passes the name it read at compile time, so this is only consulted when a
    /// source or a context is exported by hand. It reads the attribute by name, which keeps this package
    /// free of a reference to <c>DTS.DDD.Abstractions</c>.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="contextType"/> is null.</exception>
    public static string ModuleNameOf(Type contextType)
    {
        ArgumentNullException.ThrowIfNull(contextType);

        var declared = contextType.Assembly.GetCustomAttributesData()
            .Where(attribute => attribute.AttributeType.FullName == "DTS.DDD.Abstractions.Attributes.ModuleAttribute")
            .Select(attribute => attribute.ConstructorArguments is [{ Value: string name }] ? name : null)
            .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name));

        var name = declared
            ?? (contextType.Name.EndsWith("Context", StringComparison.Ordinal) && contextType.Name.Length > "Context".Length
                ? contextType.Name[..^"Context".Length]
                : contextType.Name);

        return NormalizeModuleName(name);
    }

    /// <summary>A module name as it appears in a file name: lower case, letters, digits and dashes.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is null.</exception>
    public static string NormalizeModuleName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var normalized = new StringBuilder(name.Length);
        foreach (var character in name.Trim().ToLowerInvariant())
        {
            normalized.Append(char.IsAsciiLetterOrDigit(character) ? character : '-');
        }

        return normalized.ToString().Trim('-') is { Length: > 0 } result ? result : "module";
    }

    /// <summary>
    /// The <c>supabase/migrations</c> directory of the Supabase project that contains
    /// <paramref name="start"/>: the nearest directory, from <paramref name="start"/> upwards, with a
    /// <c>supabase/config.toml</c> in it. That is how the Supabase CLI finds its project too, so the
    /// export lands where <c>supabase db push</c> looks, whether it runs from the repository root, from a
    /// project directory under <c>dotnet run</c>, or from a test's output directory.
    /// </summary>
    /// <param name="start">Where to start looking; the current directory when <see langword="null"/>.</param>
    /// <exception cref="DirectoryNotFoundException">No directory from <paramref name="start"/> up has a Supabase project.</exception>
    public static string FindDirectory(string? start = null)
    {
        for (var directory = new DirectoryInfo(start ?? Environment.CurrentDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "supabase", "config.toml")))
            {
                return Path.Combine(directory.FullName, "supabase", "migrations");
            }
        }

        throw new DirectoryNotFoundException(
            $"There is no supabase/config.toml in '{start ?? Environment.CurrentDirectory}' or any directory above it. " +
            "Run 'supabase init' in the directory that should hold the Supabase project, or pass the migrations directory explicitly.");
    }

    /// <summary>
    /// The file every migration of <paramref name="context"/> becomes, in migration order. Writes nothing.
    /// </summary>
    /// <param name="context">A context configured with the Npgsql provider; it is not opened.</param>
    /// <param name="options">How the files are written, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// The context is not on Npgsql, or a migration id does not start with a 14 digit timestamp.
    /// </exception>
    public static IReadOnlyList<SupabaseMigrationFile> Generate(DbContext context, SupabaseMigrationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Generate(context, ModuleNameOf(context.GetType()), options);
    }

    private static List<SupabaseMigrationFile> Generate(DbContext context, string module, SupabaseMigrationOptions? options)
    {
        options ??= new SupabaseMigrationOptions();

        var provider = context.Database.ProviderName;
        if (provider is not NpgsqlProviderName)
        {
            throw new InvalidOperationException(
                $"{context.GetType().Name} uses the provider '{provider}', and Supabase runs Postgres. " +
                $"Configure it with UseNpgsql to export its migrations; a connection string that points nowhere is enough, " +
                "because nothing is sent to a database.");
        }

        var migrations = context.GetService<IMigrationsAssembly>();
        var migrator = context.GetService<IMigrator>();
        var sql = context.GetService<ISqlGenerationHelper>();

        // A module with rules or contributions starts every migration by taking its policies off, so no policy
        // stops a column it reads from being dropped or changed; the access file after the migration makes
        // them again.
        var dropRules = PostgresRowAccess.RulesOf(context, options.RowAccessRules).Count > 0 || Contributes(context, options)
            ? AccessDropNote + "\n-- the way of, and the file of row access rules after this one makes them again.\n" + PostgresRowAccess.DropStatement(context) + "\n"
            : string.Empty;

        var files = new List<SupabaseMigrationFile>(migrations.Migrations.Count);
        var previous = Migration.InitialDatabase;

        foreach (var (id, type) in migrations.Migrations)
        {
            if (!MigrationIdPattern.IsMatch(id))
            {
                throw new InvalidOperationException(
                    $"The migration '{id}' does not start with a yyyyMMddHHmmss timestamp. Supabase orders migrations by " +
                    "that timestamp, so this one has no place in its history. Scaffolded migrations always have one; " +
                    "give a hand-written [Migration] id the same shape.");
            }

            var script = migrator.GenerateScript(previous, id, MigrationsSqlGenerationOptions.NoTransactions);
            var migration = migrations.CreateMigration(type, provider);

            files.Add(new SupabaseMigrationFile(id, module, Compose(id, context.GetType().Name, dropRules + script, RowLevelSecurity(migration, options, sql))));
            previous = id;
        }

        return files;
    }

    /// <summary>
    /// Compares the migrations with the files in <paramref name="directory"/>. Writes nothing.
    /// </summary>
    /// <param name="context">A context configured with the Npgsql provider; it is not opened.</param>
    /// <param name="directory">The Supabase migrations directory; it need not exist yet.</param>
    /// <param name="options">How the files are written, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">While the files write the privileges, the options' bookkeeping role is one of Postgres's or Supabase's own.</exception>
    public static SupabaseMigrationReport Compare(DbContext context, string directory = DefaultDirectory, SupabaseMigrationOptions? options = null)
        => Run(context, null, directory, options, write: false, names: null, script: null, ahead: null);

    /// <summary>
    /// Writes a file for every migration that has none, and reports on the rest. It never overwrites or
    /// deletes a file: once Supabase has applied a version it will not apply it again, so a rewritten file
    /// would change nothing on a database that already ran it and quietly diverge from one that did not.
    /// Check <see cref="SupabaseMigrationReport.IsInSync"/>, or call
    /// <see cref="EnsureInSync(DbContext, string, SupabaseMigrationOptions?)">EnsureInSync</see> afterwards.
    /// </summary>
    /// <param name="context">A context configured with the Npgsql provider; it is not opened.</param>
    /// <param name="directory">The Supabase migrations directory; it is created when missing.</param>
    /// <param name="options">How the files are written, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="directory"/> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">While the files write the privileges, the options' bookkeeping role is one of Postgres's or Supabase's own.</exception>
    public static SupabaseMigrationReport Export(DbContext context, string directory = DefaultDirectory, SupabaseMigrationOptions? options = null)
        => Run(context, null, directory, options, write: true, names: null, script: null, ahead: null);

    /// <summary>
    /// Throws unless every migration has its file, as generated, and no exported file has outlived its
    /// migration. Meant for a test, so that a migration nobody exported fails the build.
    /// </summary>
    /// <param name="context">A context configured with the Npgsql provider; it is not opened.</param>
    /// <param name="directory">The Supabase migrations directory.</param>
    /// <param name="options">How the files are written, or <see langword="null"/> for the defaults.</param>
    /// <exception cref="SupabaseMigrationsOutOfSyncException">The directory does not match the migrations.</exception>
    public static void EnsureInSync(DbContext context, string directory = DefaultDirectory, SupabaseMigrationOptions? options = null)
    {
        var report = Compare(context, directory, options);
        if (!report.IsInSync)
        {
            throw new SupabaseMigrationsOutOfSyncException([report]);
        }
    }

    /// <summary>
    /// <see cref="Export(DbContext, string, SupabaseMigrationOptions?)"/> for every source, into one
    /// directory: each after the sources that define a function its rules, access functions or contributions
    /// ask, so its access file comes after theirs, and otherwise in the order given. Needs no host: each
    /// context comes from its source's design-time factory, so this can run from a test, a small console app
    /// or the top of <c>Program.cs</c> without loading the application's configuration.
    /// </summary>
    /// <param name="sources">The contexts to export, typically one per module.</param>
    /// <param name="directory">The Supabase migrations directory, or <see langword="null"/> to <see cref="FindDirectory"/> it.</param>
    /// <param name="options">How the files are written, or <see langword="null"/> for the defaults.</param>
    /// <returns>
    /// One report per source, in the order they were exported, and where the options name a
    /// <see cref="SupabaseMigrationOptions.LoginRole"/>, one more for its file, written after all of them.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="sources"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// The options' login role is one of the roles callers run as, or, while the files write the privileges, their
    /// bookkeeping role is one of Postgres's or Supabase's own.
    /// </exception>
    public static IReadOnlyList<SupabaseMigrationReport> Export(IEnumerable<SupabaseMigrationSource> sources, string? directory = null, SupabaseMigrationOptions? options = null)
        => RunAll(sources, directory, options, write: true);

    /// <summary>
    /// <see cref="Compare(DbContext, string, SupabaseMigrationOptions?)"/> for every source, in order,
    /// against one directory. Writes nothing and needs no host.
    /// </summary>
    /// <param name="sources">The contexts to compare, typically one per module.</param>
    /// <param name="directory">The Supabase migrations directory, or <see langword="null"/> to <see cref="FindDirectory"/> it.</param>
    /// <param name="options">How the files are written, or <see langword="null"/> for the defaults.</param>
    /// <returns>
    /// One report per source, in the order an export would write them, and where the options name a
    /// <see cref="SupabaseMigrationOptions.LoginRole"/>, one more for its file.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="sources"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// The options' login role is one of the roles callers run as, or, while the files write the privileges, their
    /// bookkeeping role is one of Postgres's or Supabase's own.
    /// </exception>
    public static IReadOnlyList<SupabaseMigrationReport> Compare(IEnumerable<SupabaseMigrationSource> sources, string? directory = null, SupabaseMigrationOptions? options = null)
        => RunAll(sources, directory, options, write: false);

    /// <summary>
    /// Throws unless every source's migrations have their files, as generated, and no source has an
    /// exported file that outlived its migration. One test for the whole application:
    /// <code>
    /// [Fact]
    /// public void Supabase_has_every_migration()
    ///     => SupabaseMigrations.EnsureInSync([
    ///         SupabaseMigrationSource.For&lt;OrderingContext, OrderingContextDesignTimeFactory&gt;(),
    ///         SupabaseMigrationSource.For&lt;ShippingContext, ShippingContextDesignTimeFactory&gt;()]);
    /// </code>
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="sources"/> is null.</exception>
    /// <exception cref="SupabaseMigrationsOutOfSyncException">The directory does not match the migrations; the message covers every source.</exception>
    public static void EnsureInSync(IEnumerable<SupabaseMigrationSource> sources, string? directory = null, SupabaseMigrationOptions? options = null)
    {
        var reports = Compare(sources, directory, options);
        if (reports.Any(report => !report.IsInSync))
        {
            throw new SupabaseMigrationsOutOfSyncException(reports);
        }
    }

    /// <summary>
    /// Every source, in the order <see cref="PostgresRowAccess.Scripts"/> writes their scripts: a source before
    /// every source that asks a function it defines, because a policy or a function of another module that asks
    /// one is refused while it does not exist, and access files written in one run are numbered in the order
    /// they are written. Each script is written knowing where every module's functions live, which only the
    /// module's own context knows, and who asks them.
    /// </summary>
    private static List<SupabaseMigrationReport> RunAll(IEnumerable<SupabaseMigrationSource> sources, string? directory, SupabaseMigrationOptions? options, bool write)
    {
        ArgumentNullException.ThrowIfNull(sources);
        directory ??= FindDirectory();
        options ??= new SupabaseMigrationOptions();

        // Refused before anything is written: the role the application logs in as is no role a caller runs as.
        // Asked here rather than where it was set, since the roles may have been set after it.
        if (options.LoginRole is { } login && RunAsRoleNamed(login, options.Roles) is { } key)
        {
            throw new InvalidOperationException(
                $"The login role '{login}' is the role of {key} among the roles callers run as. The role the application logs in as only switches to those, and is a role of its own; name another, such as {ExampleLoginRole}.");
        }

        EnsureOwnBookkeepingRole(options);

        var all = sources.ToList();
        var contexts = new List<DbContext>(all.Count);
        try
        {
            foreach (var source in all)
            {
                contexts.Add(source.CreateDesignTimeContext());
            }

            var names = PostgresRowAccess.FunctionNamesOf(contexts, options.RowAccessFunctions, ExportOf(options, names: null));
            var export = ExportOf(options, names);
            foreach (var context in contexts)
            {
                EnsureDefined(context, options, export);
            }

            // One context's model ahead of its migrations holds back every access file of the run: another module's
            // file may call a function the waiting one makes.
            var ahead = contexts.Where(HasPendingModelChanges).Select(context => context.GetType().Name).ToList();

            var reports = new List<SupabaseMigrationReport>(all.Count + 1);
            foreach (var (context, script) in PostgresRowAccess.Scripts(contexts, options.RowAccessRules, options.RowAccessFunctions, export))
            {
                reports.Add(Run(context, all[contexts.IndexOf(context)].Module, directory, options, write, names, script, ahead));
            }

            // Last, so a new file comes after every module's, the access files that make the roles it grants among
            // them, and is a report of its own: it belongs to no module.
            if (options.LoginRole is { } loginRole)
            {
                reports.Add(new SupabaseMigrationReport(directory, [LoginRoleEntry(loginRole, directory, options, write)]));
            }

            return reports;
        }
        finally
        {
            foreach (var context in contexts)
            {
                context.Dispose();
            }
        }
    }

    /// <summary>
    /// Why <paramref name="options"/>' bookkeeping role, <see cref="RowAccessRoleNames.System"/>, is none the access
    /// files can make; <see langword="null"/> when it is, when none is set, and while the files write no privileges.
    /// While they write them, every file makes that role and holds it to the policies, refusing, where it is applied,
    /// one that can log in or bypass row level security. Postgres's and Supabase's own roles are not the
    /// application's to make, and the one system work most often runs as, <c>service_role</c>, bypasses row level
    /// security: so such a name is refused before anything is written, rather than by every file at deployment.
    /// Without the privileges a file makes the role only where something of it is for the role by its symbol, as
    /// <see cref="RowAccessExport"/> does, and a host whose system work runs as a role of another kind gets the
    /// files it always got.
    /// </summary>
    internal static string? NotAnOwnBookkeepingRole(SupabaseMigrationOptions options)
        => options.WriteGrants && options.Roles.System is { } system && IsPlatformRole(system)
            ? $"'{system}' is one of Postgres's or Supabase's own roles. While the access files write the privileges, each makes the bookkeeping role, without a login and held to row level security, and gives it the outbox, the inbox and the migration history: a role of the platform's is none the application makes, and one that can log in or bypass row level security fails every file where it is applied."
            : null;

    /// <summary>Throws before anything is written when <see cref="NotAnOwnBookkeepingRole"/> has a reason.</summary>
    private static void EnsureOwnBookkeepingRole(SupabaseMigrationOptions options)
    {
        if (NotAnOwnBookkeepingRole(options) is { } problem)
        {
            throw new InvalidOperationException(
                $"The bookkeeping role, Roles.System, is not one the access files can make. {problem} Set it to null where system work runs as service_role, as system=service_role in SupabaseRowAccessRoles does, or name a role of the application's own, such as ddd_system.");
        }
    }

    /// <summary>
    /// What the policies are written with: the options' roles, current user functions and contributions, where the
    /// functions of other modules live, and whether the files write privileges and force row level security.
    /// </summary>
    private static RowAccessExport ExportOf(SupabaseMigrationOptions options, IReadOnlyDictionary<string, string>? names)
        => new()
        {
            CurrentUserFunctions = options.CurrentUserFunctions,
            Roles = options.Roles,
            Contributions = [.. options.RowAccessContributions],
            Rules = [.. options.RowAccessRules],
            FunctionNames = names ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
            WriteGrants = options.WriteGrants,
            ForceRowLevelSecurity = options.ForceRowLevelSecurity,
        };

    /// <summary>Whether a row access contribution of the options writes anything for the context.</summary>
    private static bool Contributes(DbContext context, SupabaseMigrationOptions options)
    {
        var export = ExportOf(options, names: null);
        return options.RowAccessContributions.Any(contribution => contribution.Contribute(context, export) is not null);
    }

    private static SupabaseMigrationReport Run(DbContext context, string? module, string directory, SupabaseMigrationOptions? options, bool write, IReadOnlyDictionary<string, string>? names, string? script, IReadOnlyList<string>? ahead)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        if (options is not null)
        {
            EnsureOwnBookkeepingRole(options);
        }

        var files = Generate(context, module ?? ModuleNameOf(context.GetType()), options);
        var existing = ExistingFiles(directory);
        var entries = new List<SupabaseMigrationEntry>(files.Count);

        foreach (var file in files)
        {
            var path = Path.Combine(directory, file.FileName);
            var sameVersion = existing.GetValueOrDefault(file.Version) ?? [];

            if (sameVersion.FirstOrDefault(p => Path.GetFileName(p) != file.FileName) is { } taken)
            {
                entries.Add(new(file.MigrationId, SupabaseMigrationStatus.VersionTaken, taken));
            }
            else if (sameVersion.Count == 0)
            {
                if (write)
                {
                    Directory.CreateDirectory(directory);
                    File.WriteAllText(path, file.Sql, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
                }

                entries.Add(new(file.MigrationId, write ? SupabaseMigrationStatus.Created : SupabaseMigrationStatus.Missing, path));
            }
            else
            {
                // Rules added after a migration was exported do not make its file a changed one: the drop
                // at its start is compared as though neither side had it.
                var matches = string.Equals(
                    WithoutHistoryTable(WithoutProductVersion(WithoutAccessDrop(Normalize(File.ReadAllText(path))), file.MigrationId)),
                    WithoutHistoryTable(WithoutProductVersion(WithoutAccessDrop(file.Sql), file.MigrationId)),
                    StringComparison.Ordinal);
                entries.Add(new(file.MigrationId, matches ? SupabaseMigrationStatus.Unchanged : SupabaseMigrationStatus.Changed, path));
            }
        }

        var known = files.Select(f => f.MigrationId).ToHashSet(StringComparer.Ordinal);
        foreach (var path in existing.Values.SelectMany(p => p).Order(StringComparer.Ordinal))
        {
            if (ExportedFrom(path) is ({ } id, { } owner) && owner == context.GetType().Name && !known.Contains(id))
            {
                entries.Add(new(id, SupabaseMigrationStatus.Orphaned, path));
            }
        }

        options ??= new SupabaseMigrationOptions();
        names ??= PostgresRowAccess.FunctionNamesOf([context], options.RowAccessFunctions, ExportOf(options, names: null));
        ahead ??= HasPendingModelChanges(context) ? [context.GetType().Name] : [];
        var renamed = new List<RenamedResource>();
        if (Access(context, module ?? ModuleNameOf(context.GetType()), directory, existing, files, options, names, script, write, renamed, ahead) is { } access)
        {
            entries.Add(access);
        }

        return new SupabaseMigrationReport(directory, entries, renamed, ahead);
    }

    /// <summary>
    /// The module's file of row access rules: unchanged when the newest one says what the rules and the
    /// contributions say now and no migration of the module came after it, and otherwise a new one, written
    /// after everything else in the directory, so the Supabase CLI applies it last. Nothing for a module that
    /// has no rules, access functions or contributions and never had any, unless the file has something to say
    /// about it all the same: the guard of an event log, or, where the files write privileges, those of its
    /// outbox, inbox or event log, and the bookkeeping role's right to read its migration history, which the system
    /// caller reads as that role, <c>ddd_system</c> unless the project says otherwise.
    /// <para>
    /// Nothing either for a context without a migration, whatever its rules and contributions say. No migration
    /// has made its tables yet, so the file's policies would name tables that do not exist. A file written now
    /// would also sort before the module's first migration, which is added later and so has a later version. The
    /// export after that migration writes the module's first file, after it.
    /// </para>
    /// <para>
    /// Nothing new either while the model of a context of the export has changes its migrations do not make yet. The
    /// file is written from the model, so it would grant columns and make policies on tables no migration has made, and
    /// the migration that makes them, added later, would sort after it. The entry is then
    /// <see cref="SupabaseMigrationStatus.Deferred"/>, and the export after that migration writes the file, after it.
    /// </para>
    /// </summary>
    /// <param name="context">The context whose rules, access functions and contributions the file says; the access files whose first line names its type are its own.</param>
    /// <param name="module">The module the file is named after, <c>&lt;version&gt;_access.&lt;module&gt;.ddd.sql</c>.</param>
    /// <param name="directory">The Supabase migrations directory.</param>
    /// <param name="existing">The files in the directory, by version; a file written here is added to it.</param>
    /// <param name="migrations">The context's migrations, written or not; an access file older than the newest of them is written again, and none is written while there are none.</param>
    /// <param name="options">The rules, access functions and contributions to choose from, and how the file is written.</param>
    /// <param name="names">Where the access functions of every module live, by logical name.</param>
    /// <param name="script">The module's script, written with every other module's; null to write it knowing this module alone.</param>
    /// <param name="write">Whether to write a new file; when not, the file a write would add is reported missing.</param>
    /// <param name="renamed">Where the resources with members whose names changed since the newest file are added.</param>
    /// <param name="ahead">The contexts of the export whose models have changes their migrations do not make yet; while there is one, no file is written.</param>
    private static SupabaseMigrationEntry? Access(
        DbContext context,
        string module,
        string directory,
        Dictionary<string, List<string>> existing,
        List<SupabaseMigrationFile> migrations,
        SupabaseMigrationOptions options,
        IReadOnlyDictionary<string, string> names,
        string? script,
        bool write,
        List<RenamedResource> renamed,
        IReadOnlyList<string> ahead)
    {
        // A context without a migration has made no table: a file now would make policies on tables nobody made,
        // and would sort before the migration that makes them.
        if (migrations.Count == 0)
        {
            return null;
        }

        var owner = context.GetType().Name;
        var rules = PostgresRowAccess.RulesOf(context, options.RowAccessRules);
        var functions = PostgresRowAccess.FunctionsOf(context, options.RowAccessFunctions);
        var files = existing.Values.SelectMany(paths => paths)
            .Where(path => AccessOwner(path) == owner)
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .ToList();

        var export = ExportOf(options, names);
        if (rules.Count == 0 && functions.Count == 0 && files.Count == 0 && !Contributes(context, options) && !PostgresRowAccess.WritesFor(context, export))
        {
            return null;
        }

        EnsureDefined(context, options, export);

        var sql = new StringBuilder()
            .Append("-- Written by DDDToolkit from the row access rules of ").Append(owner).Append('.').Append('\n')
            .Append("-- Written from those rules; change the rules, not this file. Every file like it says what the").Append('\n')
            .Append("-- rules are now: it drops the policies the one before it made, and makes them again.").Append('\n')
            .Append('\n')
            // With the line endings every exported file has, whatever the script was written with: a contribution's
            // SQL may carry the platform's, and a file is compared with what the next run writes.
            .Append(Normalize(script ?? PostgresRowAccess.Script(context, rules, functions, export)))
            // Last, the roles the file was written for, which the application compares its own with when it starts.
            // Every file says them, so roles that change write every module's file again, and the newest file
            // applied records what the newest export said.
            .Append('\n')
            .Append(SupabaseUserRoles.RecordStatement(options.Roles))
            .ToString();

        if (files.LastOrDefault() is { } newest)
        {
            var before = Normalize(File.ReadAllText(newest));
            EnsureSignaturesKept(before, sql);
            renamed.AddRange(RenamedSince(before, sql));
        }

        var newestMigration = migrations.Max(file => file.Version)!;
        if (files.LastOrDefault() is { } latest
            && string.CompareOrdinal(VersionOf(latest), newestMigration) > 0
            && string.Equals(Normalize(File.ReadAllText(latest)), sql, StringComparison.Ordinal))
        {
            return new(Path.GetFileNameWithoutExtension(latest).Split('.')[0], SupabaseMigrationStatus.Unchanged, latest);
        }

        // A model ahead of its migrations: a file now would name columns and tables no migration has made yet, and
        // would sort before the migration that makes them.
        if (ahead.Count > 0)
        {
            return new($"{module} row access rules", SupabaseMigrationStatus.Deferred, Path.Combine(directory, $"_access.{module}.ddd.sql"));
        }

        if (!write)
        {
            return new($"{module} row access rules", SupabaseMigrationStatus.Missing, Path.Combine(directory, $"_access.{module}.ddd.sql"));
        }

        var version = NextVersion(options.TimeProvider.GetUtcNow().UtcDateTime, existing.Keys.Concat(migrations.Select(file => file.Version)));
        var path = Path.Combine(directory, $"{version}_access.{module}.ddd.sql");

        Directory.CreateDirectory(directory);
        File.WriteAllText(path, sql, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        existing[version] = [path];

        return new($"{version}_access", SupabaseMigrationStatus.Created, path);
    }

    /// <summary>
    /// Whether <paramref name="context"/>'s model has changes its migrations do not make yet, which
    /// <c>dotnet ef migrations add</c> would put in a new migration: Entity Framework compares the model with the
    /// migrations' model snapshot. Migrations without a snapshot, such as hand-written ones, say nothing of the model
    /// they make, and are taken to make this one.
    /// </summary>
    internal static bool HasPendingModelChanges(DbContext context)
        => context.GetService<IMigrationsAssembly>().ModelSnapshot is not null && context.Database.HasPendingModelChanges();

    /// <summary>
    /// Refuses SQL of the context that asks a function no module defines: a contract published without its
    /// definition, a definition whose name changed, or a contribution the host does not use. Postgres would
    /// refuse the policy when Supabase applies the file; this says so when the file is written, and names the
    /// rule. A function is asked by the name it was given with its schema, by its logical name,
    /// <c>owner/name</c>, or by the name that resolves to in the database; the functions of the contributions
    /// the host uses are defined too.
    /// </summary>
    private static void EnsureDefined(DbContext context, SupabaseMigrationOptions options, RowAccessExport export)
    {
        var asking = PostgresRowAccess.RulesOf(context, options.RowAccessRules).Select(rule => ($"The rule '{rule.Name}'", rule.Sql))
            .Concat(PostgresRowAccess.FunctionsOf(context, options.RowAccessFunctions).Select(function => ($"The access function '{function.LogicalName}'", function.Sql)));
        foreach (var contribution in options.RowAccessContributions)
        {
            if (contribution.Contribute(context, export) is { } result)
            {
                var what = $"The row access contribution {contribution.GetType().FullName}";
                asking = asking.Concat((result.Functions ?? []).Select(function => (what, function.Body ?? "")))
                    .Concat((result.Policies ?? []).Select(policy => (what, policy.Using + " " + policy.WithCheck)))
                    .Concat((result.Statements ?? []).Select(statement => (what, statement ?? "")));
            }
        }

        var defined = options.RowAccessFunctions.Where(function => function.IsQualified).Select(function => function.LogicalName)
            .Concat(export.FunctionNames.Keys)
            .Concat(export.FunctionNames.Values)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (what, sql) in asking)
        {
            if (PostgresRowAccess.FunctionsAskedBy(sql).FirstOrDefault(name => !defined.Contains(name)) is { } missing)
            {
                if (ResourceAccessAnswer.IsName(missing))
                {
                    // Asked with user.Sees<TKey>() and the like, by the resource's id: no function of a module answers it,
                    // and a contribution answers it for the context that maps the resource, which may not be among these.
                    throw new InvalidOperationException(
                        $"{what} asks {ResourceAccessAnswer.Described(missing)}, and no row access contribution this host uses answers that set for the modules exported. " +
                        "Reference the package that keeps the resource's access, Membership on Postgres for a resource with members, and mark the resource's rules [MembershipRules<TMember>], or list a contribution of your own that answers it with [assembly: UseRowAccessContribution]. " +
                        "Where it answers for another module, the one whose context maps the resource, export the modules together, SupabaseMigrations.Export with a source for each, as the build that exports every module does.");
                }

                throw new InvalidOperationException(
                    $"{what} asks the access function {missing}, which no [AccessFunction] in the modules this host references defines. " +
                    $"Define it in the module whose aggregate it is about, with [AccessFunction<TAggregate>(\"{missing}\")], reference the package whose row access contribution writes it, or list a contribution of your own that does with [assembly: UseRowAccessContribution].");
            }
        }
    }

    /// <summary>
    /// The resources with members named otherwise in <paramref name="sql"/> than in <paramref name="newest"/>, the
    /// newest access file of the module: those gone, with the class the file recorded, and those new, by the line
    /// the Membership package writes at the head of each function of a resource,
    /// <c>-- Membership of boards (Board), in form 6, ...</c>. A file written before the class was recorded names the
    /// resource alone. Which became which is not guessed: a class renamed on purpose keeps its name with
    /// <c>[Members("...")]</c>.
    /// </summary>
    private static IEnumerable<RenamedResource> RenamedSince(string newest, string sql)
    {
        var before = MembershipNamed(newest);
        var after = MembershipNamed(sql);
        return before.Where(old => !after.ContainsKey(old.Key)).Select(old => new RenamedResource(old.Key, old.Value, Gone: true))
            .Concat(after.Where(now => !before.ContainsKey(now.Key)).Select(now => new RenamedResource(now.Key, now.Value, Gone: false)))
            .ToList();
    }

    /// <summary>The resources with members an access file names, each with its class where the file records one.</summary>
    private static Dictionary<string, string?> MembershipNamed(string sql)
    {
        var named = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (Match match in MembershipLine.Matches(sql))
        {
            var name = match.Groups["name"].Value;
            if (!named.TryGetValue(name, out var known) || known is null)
            {
                named[name] = match.Groups["class"].Success ? match.Groups["class"].Value : null;
            }
        }

        return named;
    }

    /// <summary>What the Membership package's functions say of themselves at the head of their bodies: the resource's name, and its class.</summary>
    private static readonly Regex MembershipLine = new(
        @"-- Membership of (?<name>[a-z0-9.\-]+)(?: \((?<class>[A-Za-z_][A-Za-z0-9_]*)\))?, in form ",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// Refuses <paramref name="sql"/> when a function it still writes takes other parameters or returns
    /// something else than in <paramref name="newest"/>, the newest access file of the module: Postgres cannot
    /// change either in place, and cannot drop the function while policies of other modules use it, short of
    /// dropping those along with it.
    /// </summary>
    /// <exception cref="InvalidOperationException">A function changed its parameters or what it returns.</exception>
    private static void EnsureSignaturesKept(string newest, string sql)
    {
        var before = FunctionHeaders(newest);
        foreach (var (key, (name, parameters, returns)) in FunctionHeaders(sql))
        {
            if (before.TryGetValue(key, out var old) && (!SameText(old.Parameters, parameters) || !SameText(old.Returns, returns)))
            {
                throw new InvalidOperationException(
                    $"The function {name} changed from ({old.Parameters}) RETURNS {old.Returns} to ({parameters}) RETURNS {returns}. Postgres cannot change it in place while other policies use it; give it a new name.");
            }
        }

        static bool SameText(string left, string right)
            => string.Equals(Regex.Replace(left.Trim(), @"\s+", " "), Regex.Replace(right.Trim(), @"\s+", " "), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The functions an access file makes, with their names, their parameters and what they return, read from the
    /// first line of each <c>CREATE OR REPLACE FUNCTION</c>: the parameters between the parentheses after the
    /// name, and the type after <c>RETURNS</c>, up to the first of the function's options. A contributed
    /// statement may write a whole function on that line, whose options and body are not its signature. Each is
    /// found by its name without double quotes, so a file written before the schemas were quoted, which names
    /// <c>tenancy.current_seat</c>, finds the function the next one names <c>"tenancy".current_seat</c>.
    /// </summary>
    private static Dictionary<string, (string Name, string Parameters, string Returns)> FunctionHeaders(string sql)
    {
        const string Create = "CREATE OR REPLACE FUNCTION ";
        var headers = new Dictionary<string, (string, string, string)>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in sql.Split('\n').Where(line => line.StartsWith(Create, StringComparison.Ordinal)))
        {
            var header = line[Create.Length..].TrimEnd('\r');
            var open = header.IndexOf('(', StringComparison.Ordinal);
            if (open <= 0)
            {
                continue;
            }

            // The parenthesis that closes the parameters, which may hold a type's own, numeric(10, 2).
            var close = -1;
            for (int i = open, depth = 0; i < header.Length && close < 0; i++)
            {
                depth += header[i] switch { '(' => 1, ')' => -1, _ => 0 };
                close = depth == 0 ? i : -1;
            }

            if (close > open && ReturnsClause.Match(header[(close + 1)..]) is { Success: true } returns)
            {
                var name = header[..open].Trim();
                headers[name.Replace("\"", "", StringComparison.Ordinal)] = (name, header[(open + 1)..close], returns.Groups["type"].Value);
            }
        }

        return headers;
    }


    /// <summary>
    /// A version for a new file that sorts after every file in the directory, a second on from the newest
    /// when the clock is behind it, so the CLI never finds it older than what it already applied.
    /// </summary>
    private static string NextVersion(DateTime now, IEnumerable<string> taken)
    {
        const string Format = "yyyyMMddHHmmss";

        var candidate = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc);
        foreach (var version in taken)
        {
            if (DateTime.TryParseExact(version, Format, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var used)
                && used >= candidate)
            {
                candidate = used.AddSeconds(1);
            }
        }

        return candidate.ToString(Format, System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string VersionOf(string path) => MigrationFilePattern.Match(Path.GetFileName(path)) is { Success: true } match ? match.Groups[1].Value : "";

    /// <summary>The context whose rules a file holds, or null for a file that is not a file of rules.</summary>
    private static string? AccessOwner(string path)
    {
        using var reader = new StreamReader(path);
        return AccessHeader.Match(reader.ReadLine() ?? "") is { Success: true } match ? match.Groups["context"].Value : null;
    }

    private static string WithoutAccessDrop(string sql) => AccessDropBlock.Replace(sql, string.Empty);

    /// <summary>The <c>.sql</c> files the Supabase CLI would pick up, grouped by version.</summary>
    private static Dictionary<string, List<string>> ExistingFiles(string directory)
    {
        var byVersion = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        if (!Directory.Exists(directory))
        {
            return byVersion;
        }

        foreach (var path in Directory.EnumerateFiles(directory, "*.sql"))
        {
            var match = MigrationFilePattern.Match(Path.GetFileName(path));
            if (match.Success)
            {
                var version = match.Groups[1].Value;
                if (!byVersion.TryGetValue(version, out var paths))
                {
                    byVersion[version] = paths = [];
                }

                paths.Add(path);
            }
        }

        return byVersion;
    }

    /// <summary>
    /// The migration a file was exported from and the context that owns it, or nulls for a file this
    /// toolkit did not write.
    /// </summary>
    private static (string? MigrationId, string? Context) ExportedFrom(string path)
    {
        using var reader = new StreamReader(path);
        var match = Header.Match(reader.ReadLine() ?? "");

        return match.Success ? (match.Groups["id"].Value, match.Groups["context"].Value) : (null, null);
    }

    /// <summary>
    /// <c>ENABLE ROW LEVEL SECURITY</c> for each table this migration creates in a schema that asks for it.
    /// </summary>
    /// <remarks>
    /// The one line of the toolkit's in a migration's file, which is otherwise Entity Framework's SQL, writes the
    /// table's schema as the toolkit writes every schema, in double quotes (<see cref="RowAccessModel.Schema(string)"/>),
    /// and its name as Entity Framework writes it: <c>"desk"."Tickets"</c>. A table the migration gives no schema is
    /// named without one, as the <c>CREATE TABLE</c> above it names it, so the line names the table that statement made.
    /// </remarks>
    private static IEnumerable<string> RowLevelSecurity(Migration migration, SupabaseMigrationOptions options, ISqlGenerationHelper sql)
    {
        if (options.RowLevelSecuritySchemas.Count == 0)
        {
            return [];
        }

        return migration.UpOperations
            .OfType<CreateTableOperation>()
            .Where(table => options.RowLevelSecuritySchemas.Contains(table.Schema ?? SupabaseMigrationOptions.PublicSchema))
            .Select(table => "ALTER TABLE " + (table.Schema is null ? "" : RowAccessModel.Schema(table.Schema) + ".")
                + sql.DelimitIdentifier(table.Name) + " ENABLE ROW LEVEL SECURITY;");
    }

    private static string Compose(string id, string context, string script, IEnumerable<string> additions)
    {
        var file = new StringBuilder()
            .Append("-- Exported by DDDToolkit from the Entity Framework migration ").Append(id)
            .Append(" of ").Append(context).Append('.').Append('\n')
            .Append("-- Written from that migration; change the migration, not this file.").Append('\n')
            .Append('\n')
            .Append(Normalize(script).Trim('\n')).Append('\n');

        var first = true;
        foreach (var addition in additions)
        {
            if (first)
            {
                file.Append('\n').Append("-- Supabase serves this schema through its Data API, so its new tables get row level security.").Append('\n');
                first = false;
            }

            file.Append(addition).Append('\n');
        }

        return file.ToString();
    }

    /// <summary>
    /// The file with the Entity Framework version taken out of its history insert. That value is the
    /// version doing the exporting, not the one that wrote the migration, so without this every file
    /// would count as changed after an Entity Framework update that changed nothing else.
    /// </summary>
    private static string WithoutProductVersion(string sql, string migrationId)
        => Regex.Replace(
            sql,
            $@"(VALUES \('{Regex.Escape(migrationId)}', )'[^']*'\)",
            "$1'')",
            RegexOptions.CultureInvariant);

    /// <summary>
    /// The file without the statements that create Entity Framework's history table. The first migration of a context
    /// starts with them, and the provider writes them. Npgsql 10 writes a <c>DO $EF$</c> block for the schema and a
    /// <c>CREATE TABLE IF NOT EXISTS</c>. Npgsql 11 wraps both in a <c>DO $EFHistory$</c> block. Without this, the first
    /// file of every context would count as changed after a move from Entity Framework 10 to 11.
    /// </summary>
    private static string WithoutHistoryTable(string sql)
        => HistoryTable.Replace(sql, "", 1);

    private static readonly Regex HistoryTable = new(
        @"DO \$EFHistory\$\n.*?\nEND \$EFHistory\$;\n"
        + @"|(?:DO \$EF\$\n(?:(?!END \$EF\$;).)*?\nEND \$EF\$;\n)?CREATE TABLE IF NOT EXISTS [^\n]*""__EFMigrationsHistory"" \(\n.*?\n\);\n",
        RegexOptions.CultureInvariant | RegexOptions.Singleline);

    /// <summary>
    /// <c>\n</c> line endings, so the same migration exports to the same bytes on Windows and on Linux,
    /// and a checkout that converted them still compares equal.
    /// </summary>
    private static string Normalize(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal);
}
