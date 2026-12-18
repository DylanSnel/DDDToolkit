namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// DDD00120 (<c>[UserId]</c> fits a readonly record struct id over a <c>Guid</c> or a <c>string</c>) and DDD00121 (one
/// project marks one id), and what the generator writes for an id marked <c>[UserId]</c>.
/// </summary>
public class UserIdDiagnosticTests
{
    private const string Usings = "using DTS.DDD.Abstractions.Attributes;\nusing System;\n\nnamespace Sample;\n\n";

    [Fact]
    public void An_id_over_a_guid_gets_IUserId_and_the_extensions()
    {
        var result = GeneratorTestHost.Create(Usings +
            """
            [EntityId<Guid>("USR"), UserId]
            public readonly partial record struct UserId;
            """).RunCore();

        result.ShouldNotHaveDiagnostic("DDD00120").ShouldCompile();
        result.ShouldContain("UserId", "global::DTS.DDD.Access.IUserId<UserId>");
        result.ShouldContain("UserId", "global::System.Guid.TryParse(subject, out var value) ? new UserId(value) : null;");
        result.ShouldContain("UserId.UserId", "public static global::Sample.UserId RequireUserId(this global::DTS.DDD.Abstractions.Access.ICurrentUser user)");
    }

    [Fact]
    public void An_id_over_a_string_takes_the_sub_as_it_is()
    {
        var result = GeneratorTestHost.Create(Usings +
            """
            [EntityId<string>("USR"), UserId]
            public readonly partial record struct UserId;
            """).RunCore();

        result.ShouldCompile();
        result.ShouldContain("UserId", "=> new UserId(subject);");
    }

    [Theory]
    [InlineData("[EntityId<int>, UserId] public readonly partial record struct UserId;", "only a Guid or a string holds a sub claim")]
    [InlineData("[EntityId<Guid>, UserId] public partial record UserId;", "the id is no record struct")]
    public void An_id_that_cannot_hold_a_sub_is_DDD00120(string declaration, string said)
    {
        var result = GeneratorTestHost.Create(Usings + declaration).RunCore();

        result.ShouldHaveDiagnostic("DDD00120", at: "UserId").GetMessage().Should().Contain(said);
    }

    [Fact]
    public void A_second_id_marked_UserId_is_DDD00121()
    {
        var result = GeneratorTestHost.Create(Usings +
            """
            [EntityId<Guid>, UserId] public readonly partial record struct UserId;
            [EntityId<Guid>, UserId] public readonly partial record struct AccountId;
            """).RunCore();

        result.Count("DDD00121").Should().Be(1);
    }
}
