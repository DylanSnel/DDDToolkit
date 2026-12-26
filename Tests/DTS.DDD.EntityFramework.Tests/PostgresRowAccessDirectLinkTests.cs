using DTS.DDD.Abstractions.Access;
using DTS.DDD.Abstractions.Attributes;
using DTS.DDD.Access;
using DTS.DDD.EntityFramework.Conventions;
using DTS.DDD.EntityFramework.Postgres;
using DTS.DDD.EntityFramework.Tests.Converters;
using DTS.DDD.EntityFramework.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DTS.DDD.EntityFramework.Tests;

/// <summary>
/// The policies of the reactions, which belong to a comment of a ticket. The foreign keys give a reaction the id of its
/// ticket, so its policies read the ticket and skip the comments. These tests compare what each caller may do
/// with what the policies through every table allow, and check when the policies read the comments.
/// </summary>
/// <remarks>Every test writes the policies again, so the class has a fixture of its own.</remarks>
public sealed class PostgresRowAccessDirectLinkTests(PostgresRowAccessDatabase database) : IClassFixture<PostgresRowAccessDatabase>
{
    private const string AddReaction = """INSERT INTO desk."TicketCommentReactions" ("Id", "TicketCommentTicketId", "TicketCommentId", "User") VALUES (gen_random_uuid(), {0}, {1}, gen_random_uuid())""";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private static readonly CurrentUserSnapshot Alice = CurrentUserSnapshot.FromClaims(PostgresRowAccessDatabase.ClaimsOf(PostgresRowAccessDatabase.Alice, team: "north"));

    private static readonly CurrentUserSnapshot Bob = CurrentUserSnapshot.FromClaims(PostgresRowAccessDatabase.ClaimsOf(PostgresRowAccessDatabase.Bob, team: "north"));

    private static readonly CurrentUserSnapshot Carol = CurrentUserSnapshot.FromClaims(PostgresRowAccessDatabase.ClaimsOf(PostgresRowAccessDatabase.Carol, team: "south"));

    private static readonly RowAccessRule OnlyOpenTickets = RowAccessRule.For<Ticket>("Only open tickets", RowOperations.All, "{restrictive}({col:Status} = 0)");

    /// <summary>The rules of the desk, the same with a restrictive rule, rules that change without a read, and rules that only read.</summary>
    public static TheoryData<string> RuleSets => ["desk", "restrictive", "change without a read", "read only"];

    [Theory]
    [MemberData(nameof(RuleSets))]
    public async Task The_direct_policies_allow_what_the_policies_through_every_table_allow(string set)
    {
        await SeedAsync();
        var rules = RulesOf(set);

        // A restrictive policy on the comments that narrows nothing keeps the comments in the policies of the reactions.
        await WriteAsync(rules, OnComments("true"));
        var throughEveryTable = await AllowedAsync();
        (await ReactionPoliciesAsync()).Should().Contain(policy => policy.Contains("TicketComments\" p", StringComparison.Ordinal) || policy.Contains("\"TicketComments\" parent", StringComparison.Ordinal));

        await WriteAsync(rules);
        (await AllowedAsync()).Should().Equal(throughEveryTable);
        throughEveryTable.Should().Contain(line => line.EndsWith("refused", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_caller_without_the_permission_for_the_ticket_reads_and_writes_no_reaction()
    {
        await SeedAsync();
        await WriteAsync(RulesOf("desk"));

        (await ReactionPoliciesAsync()).Should().NotContain(policy => policy.Contains("\"TicketComments\" ", StringComparison.Ordinal), "the policies read the ticket alone");
        var allowed = await AllowedAsync();

        allowed.Should().Contain(["Alice reads Alice's, open for the north", "Bob reads Alice's, open for the north", "Alice insert Alice's, open for the north: 1", "Bob insert Alice's, open for the north: refused"]);
        allowed.Should().Contain(["Alice update Alice's, open for the north: 1", "Bob update Alice's, open for the north: 0", "Alice delete Alice's, open for the north: 1", "Bob delete Alice's, open for the north: 0"]);
        allowed.Should().NotContain("Carol reads Alice's, open for the north").And.NotContain("anonymous reads Alice's, open for the north");
        allowed.Should().Contain(["Carol insert Alice's, open for the north: refused", "Carol update Alice's, open for the north: 0", "Carol delete Alice's, open for the north: 0"]);
    }

    [Fact]
    public async Task A_reaction_cannot_name_a_ticket_that_its_comment_does_not_belong_to()
    {
        await SeedAsync();
        await WriteAsync(RulesOf("desk"));
        var hers = await TicketAsync("Alice's, open for the north");
        var theirs = await TicketAsync("Carol's own");

        // Alice may write under her own ticket, so the foreign key is what refuses the comment of Carol.
        var add = () => database.RunAsAsync(Alice, AddReaction, Cancellation, hers.Ticket, theirs.Comment);
        var move = () => database.RunAsAsync(Alice, """UPDATE desk."TicketCommentReactions" SET "TicketCommentId" = {1} WHERE "TicketCommentTicketId" = {0}""", Cancellation, hers.Ticket, theirs.Comment);
        var claim = () => database.RunAsAsync(Alice, AddReaction, Cancellation, theirs.Ticket, theirs.Comment);

        (await add.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
        (await move.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.ForeignKeyViolation);
        (await claim.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be(PostgresErrorCodes.InsufficientPrivilege);
    }

    [Fact]
    public async Task A_stricter_policy_on_the_comments_still_narrows_their_reactions()
    {
        await SeedAsync();
        await WriteAsync(RulesOf("desk"), OnComments("\"Text\" <> 'On Alice''s'"));
        var allowed = await AllowedAsync();

        allowed.Should().NotContain("Alice reads Alice's, open for the north").And.NotContain("Bob reads Alice's, open for the north");
        allowed.Should().Contain(["Alice insert Alice's, open for the north: refused", "Alice update Alice's, open for the north: 0", "Alice delete Alice's, open for the north: 0"]);
        allowed.Should().Contain("Carol reads Carol's own");
    }

    [Fact]
    public async Task A_policy_that_repeats_the_ticket_lets_the_reactions_pass_over_the_comments()
    {
        await SeedAsync();
        await WriteAsync(RulesOf("desk"), OnComments("EXISTS (SELECT 1 FROM desk.\"Tickets\" r WHERE r.\"Id\" = \"TicketId\")", repeatsTheRoot: true));

        (await ReactionPoliciesAsync()).Should().NotContain(policy => policy.Contains("\"TicketComments\" ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_script_stops_at_a_policy_on_the_comments_that_somebody_wrote_by_hand()
    {
        await SeedAsync();
        await database.RunAsOwnerAsync("""CREATE POLICY "No secrets" ON desk."TicketComments" AS RESTRICTIVE FOR SELECT TO authenticated USING ("Text" <> 'secret')""", Cancellation);
        try
        {
            var write = () => WriteAsync(RulesOf("desk"));

            (await write.Should().ThrowAsync<PostgresException>()).Which.MessageText.Should().Contain("No secrets").And.Contain("TicketComments");
        }
        finally
        {
            await database.RunAsOwnerAsync("""DROP POLICY "No secrets" ON desk."TicketComments" """, Cancellation);
        }
    }

    [Fact]
    public async Task The_script_stops_when_the_database_has_no_foreign_key_to_the_comments()
    {
        await SeedAsync();
        await using var model = DeskContext.Create();
        var script = PostgresRowAccess.Script(model, RulesOf("desk"), [DeskRules.IsWatcher]);

        var write = () => database.RunAsOwnerAsync(
            $"""
            BEGIN;
            DO $$ DECLARE f text; BEGIN
                SELECT conname INTO f FROM pg_constraint WHERE conrelid = 'desk."TicketCommentReactions"'::regclass AND contype = 'f';
                EXECUTE format('ALTER TABLE desk."TicketCommentReactions" DROP CONSTRAINT %I', f);
            END $$;
            {script}
            COMMIT;
            """, Cancellation);

        (await write.Should().ThrowAsync<PostgresException>()).Which.MessageText.Should().Contain("rely on a validated foreign key");
    }

    [Fact]
    public void A_key_without_the_id_of_the_ticket_keeps_the_comments_in_the_policies()
    {
        using var model = CommentKeyContext.Create();
        var script = PostgresRowAccess.Script(model, [DeskRules.Owners]);

        script.Should().Contain("USING (EXISTS (SELECT 1 FROM \"desk\".\"TicketComments\" parent WHERE parent.\"Id\" = \"desk\".\"TicketCommentReactions\".\"TicketCommentId\"))");
        script.Should().NotContain("rely on a validated foreign key");
        RowAccessModel.EntityTablesOf(model.Model.FindEntityType(typeof(Ticket))!).Single(chain => chain.Links.Count == 2).ToRoot.Should().BeNull();
    }

    [Fact]
    public void EntityTablesOf_gives_the_one_step_to_the_root()
    {
        using var model = DeskContext.Create();

        var chain = RowAccessModel.EntityTablesOf(model.Model.FindEntityType(typeof(Ticket))!).Single(chain => chain.Links.Count == 2);

        chain.ToRoot.Should().BeEquivalentTo(new EntityTableLink("\"desk\".\"Tickets\"", ["\"Id\""], ["\"TicketCommentTicketId\""]));
    }

    private static RowAccessRule[] RulesOf(string set) => set switch
    {
        "desk" => PostgresRowAccessDatabase.Rules,
        "restrictive" => [.. PostgresRowAccessDatabase.Rules, OnlyOpenTickets],
        "change without a read" => [DeskRules.Public, RowAccessRule.For<Ticket>("The north changes its tickets", RowOperations.Change, "{col:Team} = 'north'", RowAccessRoles.User)],
        "read only" => [DeskRules.Teammates, DeskRules.Public],
        _ => throw new ArgumentOutOfRangeException(nameof(set), set, null),
    };

    /// <summary>A contribution of an application with a restrictive policy on the comments.</summary>
    private static SpotContribution OnComments(string condition, bool repeatsTheRoot = false)
        => new("comments", context => new(
            [],
            [new ContributedPolicy(SpotContribution.Of<TicketComment>(context), "On the comments", "SELECT", RowAccessRoles.User, condition, null, Restrictive: true) { RepeatsTheRoot = repeatsTheRoot }],
            []));

    private async Task WriteAsync(RowAccessRule[] rules, params IRowAccessContribution[] contributions)
    {
        await using var model = DeskContext.Create();
        await database.RunAsOwnerAsync(PostgresRowAccess.Script(model, rules, [DeskRules.IsWatcher], new RowAccessExport { Contributions = contributions }), Cancellation);
    }

    /// <summary>Gives every ticket's comment one reaction. The tests change nothing, so the first test adds them.</summary>
    private async Task SeedAsync()
    {
        database.Require();
        await database.RunAsOwnerAsync(
            """
            INSERT INTO desk."TicketCommentReactions" ("Id", "TicketCommentTicketId", "TicketCommentId", "User")
            SELECT gen_random_uuid(), c."TicketId", c."Id", gen_random_uuid() FROM desk."TicketComments" c
            WHERE NOT EXISTS (SELECT 1 FROM desk."TicketCommentReactions" r WHERE r."TicketCommentId" = c."Id")
            """, Cancellation);
    }

    private async Task<(Guid Ticket, Guid Comment)> TicketAsync(string title) => (await TicketsAsync()).Where(each => each.Title == title).Select(each => (each.Ticket, each.Comment)).Single();

    private async Task<List<(string Title, Guid Ticket, Guid Comment)>> TicketsAsync()
    {
        await using var connection = await database.OpenAsOwnerAsync(Cancellation);
        await using var command = new NpgsqlCommand("""SELECT t."Title", t."Id", c."Id" FROM desk."Tickets" t JOIN desk."TicketComments" c ON c."TicketId" = t."Id" ORDER BY t."Title" """, connection);
        await using var reader = await command.ExecuteReaderAsync(Cancellation);
        var tickets = new List<(string, Guid, Guid)>();
        while (await reader.ReadAsync(Cancellation))
        {
            tickets.Add((reader.GetString(0), reader.GetGuid(1), reader.GetGuid(2)));
        }

        return tickets;
    }

    /// <summary>The conditions of the policies on the reactions, as Postgres prints them.</summary>
    private async Task<List<string>> ReactionPoliciesAsync()
    {
        await using var connection = await database.OpenAsOwnerAsync(Cancellation);
        await using var command = new NpgsqlCommand("""SELECT replace(coalesce(qual, '') || coalesce(with_check, ''), 'desk.', '') FROM pg_policies WHERE schemaname = 'desk' AND tablename = 'TicketCommentReactions'""", connection);
        await using var reader = await command.ExecuteReaderAsync(Cancellation);
        var policies = new List<string>();
        while (await reader.ReadAsync(Cancellation))
        {
            policies.Add(reader.GetString(0));
        }

        return policies;
    }

    /// <summary>What each caller may do with the reactions of each ticket, one line per caller, command and ticket. Every write is rolled back.</summary>
    private async Task<List<string>> AllowedAsync()
    {
        var lines = new List<string>();
        (string Name, CurrentUserSnapshot Caller)[] callers = [("Alice", Alice), ("Bob", Bob), ("Carol", Carol), ("anonymous", CurrentUserSnapshot.Anonymous)];
        var tickets = await TicketsAsync();
        foreach (var (name, caller) in callers)
        {
            foreach (var (title, ticket, comment) in tickets)
            {
                await using (var context = database.CreateContext(caller))
                {
                    if (await context.Database.SqlQueryRaw<int>("""SELECT count(*)::int AS "Value" FROM desk."TicketCommentReactions" WHERE "TicketCommentTicketId" = {0}""", ticket).SingleAsync(Cancellation) > 0)
                    {
                        lines.Add($"{name} reads {title}");
                    }
                }

                lines.Add($"{name} insert {title}: {await TryAsync(caller, AddReaction, ticket, comment)}");
                lines.Add($"{name} update {title}: {await TryAsync(caller, """UPDATE desk."TicketCommentReactions" SET "User" = gen_random_uuid() WHERE "TicketCommentTicketId" = {0}""", ticket)}");
                lines.Add($"{name} delete {title}: {await TryAsync(caller, """DELETE FROM desk."TicketCommentReactions" WHERE "TicketCommentTicketId" = {0}""", ticket)}");
            }

            // A ticket of the team with a comment and a reaction in one transaction, which a Create rule allows.
            var (filed, first) = (Guid.NewGuid(), Guid.NewGuid());
            lines.Add($"{name} files a ticket with a reaction: " + await TryAsync(
                caller,
                """
                INSERT INTO desk."Tickets" ("Id", "Title", "Owner", "Team", "Status", "IsPublic", "Version") VALUES ({0}, 'New', NULL, 'north', 0, false, 1);
                INSERT INTO desk."TicketComments" ("Id", "TicketId", "Text") VALUES ({1}, {0}, 'First');
                INSERT INTO desk."TicketCommentReactions" ("Id", "TicketCommentTicketId", "TicketCommentId", "User") VALUES (gen_random_uuid(), {0}, {1}, gen_random_uuid());
                """, filed, first));
        }

        return lines;
    }

    private async Task<string> TryAsync(CurrentUserSnapshot caller, string sql, params object[] parameters)
    {
        await using var context = database.CreateContext(caller);
        await using var transaction = await context.Database.BeginTransactionAsync(Cancellation);
        try
        {
            return (await context.Database.ExecuteSqlRawAsync(sql, parameters, Cancellation)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        catch (PostgresException refusal) when (refusal.SqlState == PostgresErrorCodes.InsufficientPrivilege)
        {
            return "refused";
        }
        finally
        {
            await transaction.RollbackAsync(Cancellation);
        }
    }

    /// <summary>The desk with comments whose key is their own id, so a reaction has no id of its ticket.</summary>
    private sealed class CommentKeyContext(DbContextOptions<CommentKeyContext> options) : DbContext(options)
    {
        public static CommentKeyContext Create() => new(new DbContextOptionsBuilder<CommentKeyContext>().UseNpgsql("Host=nowhere.invalid;Database=unused").Options);

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("desk");
            modelBuilder.Entity<Ticket>().OwnsMany(ticket => ticket.Comments, comment =>
            {
                comment.HasKey(each => each.Id);
                comment.OwnsMany(each => each.Reactions);
            });
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.AddDDDToolkitConventions();
            configurationBuilder.AddEfTestsConverters();
        }
    }
}
