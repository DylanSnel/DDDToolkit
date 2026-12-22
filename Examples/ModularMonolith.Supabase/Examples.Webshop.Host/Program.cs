using DTS.DDD.Auth.Supabase;
using DTS.DDD.AspNetCore.Bff;
using DTS.DDD.Auth.Supabase.AspNetCore;
using DTS.DDD.EntityFramework.Postgres;
using DTS.DDD.EntityFramework.Supabase;
using DTS.DDD.EntityFramework;
using Examples.Webshop.Catalog.Api;
using Examples.Webshop.Catalog;
using Examples.Webshop.Host;
using Examples.Hosting;
using Examples.Webshop.Inventory.Api;
using Examples.Webshop.Inventory;
using Examples.Webshop.Ordering.Api;
using Examples.Webshop.Ordering;
using Examples.Webshop.Payments.Api;
using Examples.Webshop.Payments;
using Examples.Webshop.Shipping.Api;
using Examples.Webshop.Shipping;
using DTS.DDD.HotChocolate.Fusion.InMemory;
using DTS.DDD.HotChocolate.Subscriptions;
using DTS.DDD.Messaging.Postgres;
using DTS.DDD.Startup;
using Npgsql;

// There is no export command here. The project file turns the Supabase export on, and the build writes
// supabase/migrations from every [SupabaseMigrations] context this host references; see the csproj.

var builder = WebApplication.CreateBuilder(args);

// Traces, metrics and logs to the Aspire dashboard when the AppHost runs this; nothing noticeable when
// it runs on its own.
builder.AddServiceDefaults();

// What is the host's to decide: domain events that stay inside a module are published through the
// toolkit's mediator. Each module registers its own handlers. Everything else about storage and messaging
// is each module's own business.
builder.Services.AddDDDToolkitEntityFramework(options => options.DispatchWithMediator());

// Two ways to run. With no connection string, each module gets a SQLite file of its own: five databases
// rather than one is the cheapest way to be sure no query and no transaction ever crosses the boundary.
// With ConnectionStrings:Supabase (the "supabase" launch profile, or the AppHost), the modules share one
// Postgres database, as they would on one Supabase project, each in a schema of its own.
var supabase = builder.Configuration.GetConnectionString("Supabase") is { Length: > 0 } connectionString
    ? connectionString
    : null;

var database = supabase is not null ? ModuleDatabase.Supabase(supabase) : ModuleDatabase.Sqlite();

// Who is asking. With Supabase:Url set too, a request may carry the access token Supabase Auth gave a
// signed-in user, the one supabase-js holds, and every module's queries for that request run as that user.
// Supabase's policies then decide what each caller sees, as they would for the Data API: an order is its
// customer's, by the rules in Ordering's Domain/Aggregates/Orders/Access, which the build writes into
// supabase/migrations as ..._access.ordering.ddd.sql. A request without a token runs as anon, and can
// still place and follow an order as a guest. Work outside a request, such as the outbox
// pollers, runs as the role the host logged in as. A token signed with a key the project's Auth publishes is
// checked with that key: a hosted project signs that way, and so does the stack the Supabase CLI starts.
// With Supabase:JwtSecret set, a token signed with that secret is taken as well, each kind checked with its
// own kind of key: the launch profiles and the AppHost set the local stack's secret, for a project still on
// the legacy secret and for a token made by hand.
var signedIn = supabase is not null && builder.Configuration["Supabase:Url"] is { Length: > 0 };
if (signedIn)
{
    var project = new SupabaseAuthOptions
    {
        ProjectUrl = builder.Configuration["Supabase:Url"]!,
        JwtSecret = builder.Configuration["Supabase:JwtSecret"],   // unset: published keys only
    };
    builder.Services.AddAuthentication().AddSupabaseJwtBearer(project);

    // A web app on this origin signs in at /bff/sign-in/password and holds no token. The API keeps the tokens of the
    // session and the browser gets the cookie bff-session. Without a store the tokens live in that cookie, encrypted
    // with Data Protection. The gateway of the local stack needs the publishable key in Supabase:PublishableKey.
    // GET /bff/session returns the email of the access token, and POST /bff/recover sends the mail that resets a
    // password. A request whose cookie names no session gets 401, and the answer expires the cookie.
    builder.Services.AddSupabaseBff(project, bff => bff.PublishableKey = builder.Configuration["Supabase:PublishableKey"]);

    // Every module's context is wired with UseDDDToolkit, which brings this to each context on Postgres: nothing
    // else to write for the modules' queries to run as their caller. The roles are the defaults but one, which the
    // project file says and the build records here: system=none, so the work outside a request runs as the role
    // the host logged in as rather than as the bookkeeping role ddd_system.
    builder.Services.AddSupabaseRowLevelSecurity();

    // Row level security brings start-up checks of the role the host logs in as, and one is that it owns nothing.
    // This host logs in as postgres, which owns the modules' tables, as the Supabase page starts out: the policies
    // hold each request to its caller, and the work outside a request runs as the owner on purpose. So that one
    // check is off, with the reason. The Tenancy sample logs in as a role that owns nothing, and runs it.
    builder.Services.SkipStartupCheck(
        PostgresRowAccessChecks.LoginRoleOwnsNothingCheck,
        reason: "the host logs in as postgres, the owner of the modules' tables, and its background work runs as that owner on purpose");
}

// How the modules hear from each other. No module names another here or anywhere: each one says what it
// publishes and what it listens to, and the host only chooses the road between them.
var host = builder.Configuration["Messaging"] is "pgmq"
    ? OverSupabaseQueues(builder.Services, database, supabase)
    : ModuleHost.InProcess(database);

// Whoever holds a GraphQL subscription to an order hears about it too, whichever road the modules take.
host = host.AlsoSendTo<GraphQlSubscriptionSink>()
    // GraphQL: each module registers its own source schema; the subscriptions' transport is this host's.
    .WithGraphQL(graphql => graphql.AddInMemorySubscriptions());

builder.Services.AddCatalogModule(host);
builder.Services.AddOrderingModule(host);
builder.Services.AddInventoryModule(host);
builder.Services.AddPaymentsModule(host);
builder.Services.AddShippingModule(host);

// On Supabase the migrations are the CLI's to apply, from supabase/migrations, and the host applies none: it checks
// that the database has every one before it starts. One call for every module: each marks its context
// [SupabaseMigrations], and the Supabase package's generator found every marked context this host references and
// wrote the call into it, in the namespace named after the host's assembly. On SQLite each module creates its file
// itself, and there is nothing to check.
if (supabase is not null)
{
    builder.Services.AddSupabaseMigrations();
}

// One GraphQL schema over the five modules' source schemas, composed by Fusion in this process, at
// /graphql next to the REST endpoints.
builder.Services.AddInMemoryFusionGateway();

// Before the server binds its port, every check the registrations above brought: every module's context is
// wired through the toolkit, and on Supabase every module has all of its migrations applied: the host refuses to
// start while one is missing. With row level security, the role the host logs in as may also become every caller.
// On SQLite each module creates its file itself, before the checks run.
builder.Services.RunStartupChecks();

var app = builder.Build();

app.UseWebSockets();

if (signedIn)
{
    app.UseBff();
    app.UseAuthentication();
    app.MapSupabaseBff();
}

// Each module brings its own endpoints, so a host that runs a different selection of modules serves
// exactly their part of the API.
app.MapCatalogEndpoints();
app.MapOrderingEndpoints();
app.MapInventoryEndpoints();
app.MapPaymentsEndpoints();
app.MapShippingEndpoints();
app.MapInMemoryFusionGateway();
app.MapDefaultEndpoints();

await app.RunAsync();

// The modules talk through Supabase Queues instead of in process. Every module's outbox sends to one
// queue in the same database, and this host reads it back into the modules, through the same inboxes as
// the in-process sink. A handler runs the same way for a message from the queue and a message from
// the in-process sink. The modules do not change. This setup is the step before a module moves to its own
// process. Its messages already go through a queue in the
// database, so the move does not change how the module receives them.
//
// One queue for the whole shop, because Supabase ships pgmq 1.5, and the topic routing that would give
// each module a queue bound to what it handles (Microservices.Pgmq uses it) came in pgmq 1.11. The
// extension itself is turned on by a migration, supabase/migrations/..._enable_queues.sql.
static ModuleHost OverSupabaseQueues(IServiceCollection services, ModuleDatabase database, string? supabase)
{
    var queues = NpgsqlDataSource.Create(supabase
        ?? throw new InvalidOperationException("Messaging=pgmq needs ConnectionStrings:Supabase: the queues live in the database."));

    services.AddPgmqSink(queues, pgmq => pgmq.UseQueue("shop"));
    services.AddPgmqConsumer(queues, "shop");

    return new ModuleHost(database, outbox => outbox.SendToPgmq());
}
