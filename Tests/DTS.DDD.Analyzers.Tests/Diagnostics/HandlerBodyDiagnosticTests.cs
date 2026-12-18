namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// DDD00120: <c>Handle</c> compares the caller's id with a member of the request. DDD00121: <c>Handle</c> of a request
/// whose response is a <c>Result</c> throws an <c>ErrorException</c>.
/// </summary>
public class HandlerBodyDiagnosticTests
{
    private const string Accounts =
        """
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using DTS.DDD.Abstractions.Access;
        using DTS.DDD.Abstractions.Attributes;
        using DTS.DDD.Access;
        using DTS.DDD.Mediator;
        using DTS.DDD.Results;

        namespace Harbor.Accounts;

        public readonly record struct AccountId(Guid Value);

        [EntityId<Guid>, UserId]
        public readonly partial record struct MemberId;

        public sealed record Account(AccountId Id);

        public sealed record AccountNotFound() : NotFoundError("accounts.not-found", "There is no such account.");

        public sealed record GetAccountQuery(AccountId Account, Guid Owner, MemberId Member) : IResultQuery<Account>;

        public sealed class CurrentAccountId : IOwnedByCurrentUser<AccountId>
        {
            public AccountId? Find(ICurrentUser user) => user.IdOrNull is { } id ? new AccountId(id) : null;
        }

        // Stands in for DTS Pro's CurrentTenant<TTenantId, TSeatId>. The analyzer matches it by name and arity.
        public sealed class CurrentTenant<TTenantId, TSeatId>
        {
            public TSeatId Seat { get; init; } = default!;
        }

        public static class MyAccount
        {
            public static AccountId IdOf(ICurrentUser user) => new(user.Id);
        }
        """;

    private static GeneratorRunOutcome Run(string body)
        => GeneratorTestHost.Create(Accounts, "Accounts.cs")
            .WithMediator()
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .WithSource(
                $$"""
                using System;
                using System.Threading;
                using System.Threading.Tasks;
                using DTS.DDD.Abstractions.Access;
                using DTS.DDD.Access;
                using DTS.DDD.Mediator;
                using DTS.DDD.Results;

                namespace Harbor.Accounts;

                public sealed class GetAccountHandler(ICurrentUser user, CurrentAccountId owned, CurrentTenant<Guid, Guid> tenant) : IResultQueryHandler<GetAccountQuery, Account>
                {
                    public async ValueTask<Result<Account>> Handle(GetAccountQuery query, CancellationToken cancellationToken)
                    {
                        await Task.Yield();
                        {{body}}
                    }
                }
                """,
                "GetAccount.cs")
            .RunCore();

    [Theory]
    [InlineData("if (query.Owner != user.Id) { return new AccountNotFound(); } return new Account(query.Account);", "query.Owner != user.Id")]
    [InlineData("if (query.Owner != user.IdOrNull) { return new AccountNotFound(); } return new Account(query.Account);", "query.Owner != user.IdOrNull")]
    [InlineData("if (query.Account != MyAccount.IdOf(user)) { return new AccountNotFound(); } return new Account(query.Account);", "query.Account != MyAccount.IdOf(user)")]
    [InlineData("var me = new AccountId(user.Id); if (query.Account.Value != me.Value) { return new AccountNotFound(); } return new Account(query.Account);", "query.Account.Value != me.Value")]
    [InlineData("if (query.Owner != tenant.Seat) { return new AccountNotFound(); } return new Account(query.Account);", "query.Owner != tenant.Seat")]
    [InlineData("if (!query.Account.Equals(owned.Find(user))) { return new AccountNotFound(); } return new Account(query.Account);", "query.Account.Equals(owned.Find(user))")]
    public void A_comparison_of_the_callers_id_with_the_request_is_reported(string body, string at)
        => Run(body).ShouldHaveDiagnostic("DDD00120", at: at);

    [Theory]
    [InlineData("if (query.Member != user.MemberId) { return new AccountNotFound(); } return new Account(query.Account);", "query.Member != user.MemberId")]
    [InlineData("if (!query.Member.Equals(user.MemberIdOrNull)) { return new AccountNotFound(); } return new Account(query.Account);", "query.Member.Equals(user.MemberIdOrNull)")]
    public void A_comparison_of_a_generated_user_id_property_with_the_request_is_reported(string body, string at)
    {
        if (!CompilerFacts.HasExtensionBlocks)
        {
            // A compiler before C# 14 gets no extension properties, so user.MemberId does not exist there.
            Run(body).CompilationErrors.Should().Contain(error => error.Id == "CS1061");
            return;
        }

        Run(body).ShouldHaveDiagnostic("DDD00120", at: at);
    }

    [Theory]
    [InlineData("var owner = user.Id; return new Account(new AccountId(owner));")]
    [InlineData("if (query.Owner == Guid.Empty) { return new AccountNotFound(); } return new Account(query.Account);")]
    [InlineData("var other = Guid.NewGuid(); return other == user.Id ? new AccountNotFound() : new Account(query.Account);")]
    public void Using_the_callers_id_without_comparing_it_with_the_request_reports_nothing(string body)
        => Run(body).AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00120");

    [Theory]
    [InlineData("throw new AccountNotFound().ToException();", "throw new AccountNotFound().ToException();")]
    [InlineData("return query.Owner == Guid.Empty ? throw new AccountNotFound().ToException() : new Account(query.Account);", "throw new AccountNotFound().ToException()")]
    public void A_thrown_error_in_a_result_handler_is_reported(string body, string at)
        => Run(body).ShouldHaveDiagnostic("DDD00121", at: at);

    [Theory]
    [InlineData("return new AccountNotFound();")]
    [InlineData("ArgumentNullException.ThrowIfNull(query); throw new InvalidOperationException(\"A bug.\");")]
    [InlineData("Func<Result<Account>> later = () => throw new AccountNotFound().ToException(); return later();")]
    public void A_returned_error_or_another_exception_reports_nothing(string body)
        => Run(body).AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00121");

    [Fact]
    public void A_handler_of_a_request_without_a_result_may_throw_an_error()
    {
        var outcome = GeneratorTestHost.Create(Accounts, "Accounts.cs")
            .WithMediator()
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .WithSource(
                """
                using System.Threading;
                using System.Threading.Tasks;
                using DTS.DDD.Mediator;

                namespace Harbor.Accounts;

                public sealed record CloseAccountCommand(AccountId Account) : ICommand;

                public sealed class CloseAccountHandler : ICommandHandler<CloseAccountCommand>
                {
                    public ValueTask<Unit> Handle(CloseAccountCommand command, CancellationToken cancellationToken)
                        => throw new AccountNotFound().ToException();
                }
                """,
                "CloseAccount.cs")
            .RunCore();

        outcome.AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00121");
    }
}
