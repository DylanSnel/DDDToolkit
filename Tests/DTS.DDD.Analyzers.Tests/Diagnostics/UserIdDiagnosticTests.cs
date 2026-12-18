namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// DDD00125 (<c>[UserId]</c> fits a readonly record struct id over a <c>Guid</c> or a <c>string</c>) and DDD00126 (one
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

        result.ShouldNotHaveDiagnostic("DDD00125").ShouldCompile();
        result.ShouldContain("UserId", "global::DTS.DDD.Access.IUserId<UserId>");
        result.ShouldContain("UserId", "global::System.Guid.TryParse(subject, out var value) ? new UserId(value) : null;");
        if (!CompilerFacts.HasExtensionBlocks)
        {
            result.GeneratedSources.Should().NotContain(source => source.HintName.Contains("UserId.UserId"), "a compiler before C# 14 has no extension blocks");
            return;
        }

        result.ShouldContain("UserId.UserId", "extension(global::DTS.DDD.Abstractions.Access.ICurrentUser user)");
        result.ShouldContain("UserId.UserId", "public global::Sample.UserId UserId");
        result.ShouldContain("UserId.UserId", "public global::Sample.UserId? UserIdOrNull");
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
    public void An_id_that_cannot_hold_a_sub_is_DDD00125(string declaration, string said)
    {
        var result = GeneratorTestHost.Create(Usings + declaration).RunCore();

        result.ShouldHaveDiagnostic("DDD00125", at: "UserId").GetMessage().Should().Contain(said);
    }

    [Fact]
    public void A_second_id_marked_UserId_is_DDD00126()
    {
        var result = GeneratorTestHost.Create(Usings +
            """
            [EntityId<Guid>, UserId] public readonly partial record struct UserId;
            [EntityId<Guid>, UserId] public readonly partial record struct AccountId;
            """).RunCore();

        result.Count("DDD00126").Should().Be(1);
    }
}
