namespace DTS.DDD.Analyzers.Tests.Diagnostics;

/// <summary>
/// DDD00131: a comparison of a value object with its always-valid twin is false for equal components. A comparison of two
/// values of one type, a comparison of the components and an expression tree are not reported.
/// </summary>
public class TwinComparisonDiagnosticTests
{
    private static GeneratorRunOutcome Run(string expression)
        => GeneratorTestHost.Create(
                """
                using DTS.DDD.Abstractions.Attributes;

                namespace Shop;

                [SingleValueObject<string>]
                public partial record EmailAddress;

                [ValueObject]
                public partial record Money(decimal Amount, string Currency);
                """,
                "Values.cs")
            .WithAnalyzers(GeneratorTestHost.CoreAnalyzers())
            .WithSource(
                $$"""
                using System;
                using System.Collections.Generic;
                using System.Linq;
                using System.Linq.Expressions;

                namespace Shop;

                public static class Caller
                {
                    public static object Run(EmailAddress plain, ValidEmailAddress twin, Money price, ValidMoney checkedPrice, IQueryable<Money> prices, IEnumerable<Money> list)
                        => {{expression}};
                }
                """,
                "Caller.cs")
            .RunCore();

    [Theory]
    [InlineData("plain == twin")]
    [InlineData("twin == plain")]
    [InlineData("plain != twin")]
    [InlineData("plain.Equals(twin)")]
    [InlineData("twin.Equals(plain)")]
    [InlineData("Equals(plain, twin)")]
    [InlineData("price == checkedPrice")]
    public void A_comparison_of_a_value_object_and_its_twin_is_reported(string expression)
        => Run(expression).ShouldHaveDiagnostic("DDD00131", at: expression);

    [Fact]
    public void A_comparison_behind_a_null_check_is_reported()
        => Run("plain?.Equals(twin)!").AnalyzerDiagnostics.Should().ContainSingle(diagnostic => diagnostic.Id == "DDD00131");

    [Fact]
    public void A_comparison_in_a_delegate_is_reported()
        => Run("list.Where(item => item == checkedPrice)").ShouldHaveDiagnostic("DDD00131", at: "item == checkedPrice");

    [Theory]
    [InlineData("plain == new EmailAddress(\"ada@example.com\")")]
    [InlineData("plain.ToValid() == twin")]
    [InlineData("plain.Value == twin.Value")]
    [InlineData("twin == null")]
    [InlineData("plain is null")]
    [InlineData("prices.Where(item => item == checkedPrice)")]
    [InlineData("from item in prices where item == checkedPrice select item")]
    public void A_comparison_of_one_type_or_in_an_expression_tree_is_not_reported(string expression)
        => Run(expression).AnalyzerDiagnostics.Should().NotContain(diagnostic => diagnostic.Id == "DDD00131");
}
