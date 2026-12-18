namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// <c>IsAuthenticated</c> carries <c>[MemberNotNullWhen(true, ...)]</c> for <c>ICurrentUser.IdOrNull</c>,
/// <c>IRowUser.Id</c> and <c>CurrentUserSnapshot.Id</c>. Code that tested it reads <c>.Value</c> without CS8629. Code
/// that did not test it still gets the warning. <c>ICurrentUser.Id</c> is a <see cref="System.Guid"/>.
/// </summary>
public class CurrentUserNullabilityTests
{
    [Theory]
    [InlineData("ICurrentUser", "IdOrNull")]
    [InlineData("IRowUser", "Id")]
    [InlineData("CurrentUserSnapshot", "Id")]
    public void After_IsAuthenticated_answered_true_the_id_has_a_value(string type, string member)
    {
        var result = Compile(type,
            $$"""
            if (!user.IsAuthenticated)
            {
                throw new InvalidOperationException("Only a signed-in user gets here.");
            }

            Guid id = user.{{member}}.Value;
            return id;
            """);

        result.CompilationDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "CS8629", "IsAuthenticated answered true, so Id has a value");
    }

    [Theory]
    [InlineData("ICurrentUser", "IdOrNull")]
    [InlineData("IRowUser", "Id")]
    [InlineData("CurrentUserSnapshot", "Id")]
    public void Without_the_test_the_id_may_be_null(string type, string member)
    {
        var result = Compile(type,
            $$"""
            Guid id = user.{{member}}.Value;
            return id;
            """);

        result.CompilationDiagnostics.Should().ContainSingle(diagnostic => diagnostic.Id == "CS8629", "nothing said that Id has a value");
    }

    [Fact]
    public void Id_of_ICurrentUser_returns_the_id_as_a_guid()
    {
        var result = Compile("ICurrentUser", "return user.Id;");

        result.CompilationDiagnostics.Should().NotContain(diagnostic => diagnostic.Severity >= Microsoft.CodeAnalysis.DiagnosticSeverity.Warning);
    }

    private static GeneratorRunOutcome Compile(string type, string body)
        => GeneratorTestHost.Create(
            $$"""
            using System;
            using DTS.DDD.Abstractions.Access;

            namespace Sample;

            public static class Reader
            {
                public static Guid IdOf({{type}} user)
                {
                    {{body}}
                }
            }
            """).RunCore().ShouldCompile();
}
