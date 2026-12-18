using System.Text.Json;
using DTS.DDD.Access;
using DTS.DDD.Exceptions;
using DTS.DDD.HotChocolate.Tests.Domain;
using DTS.DDD.Invariants;
using DTS.DDD.Localization;
using DTS.DDD.Validation;
using FluentAssertions;
using HotChocolate;
using HotChocolate.Execution;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Tests;

/// <summary>
/// <c>AddDDDToolkitErrors()</c>: the toolkit's failure exceptions reach a GraphQL client as one error per
/// failure, each with a code to branch on, in the reader's language when a localizer is registered.
/// </summary>
public class FailureErrorFilterTests
{
    [Fact]
    public async Task An_invalid_value_object_becomes_one_error_with_the_first_failure_and_every_failure_in_a_list()
    {
        var errors = await ErrorsAsync("{ refuse }");

        var error = errors.Should().ContainSingle("the Fusion gateway keeps one error per path").Which;
        error.GetProperty("message").GetString().Should().Be("A street is at most 40 characters.");
        Extensions(error).GetProperty("code").GetString().Should().Be("Street.TooLong");
        Extensions(error).GetProperty("field").GetString().Should().Be("Street");
        Extensions(error).GetProperty("arguments").GetProperty("MaxLength").GetInt32().Should().Be(40);
        error.GetProperty("path")[0].GetString().Should().Be("refuse");

        var failures = Extensions(error).GetProperty("failures").EnumerateArray().ToList();
        failures.Select(failure => failure.GetProperty("code").GetString()).Should().Equal("Street.TooLong", "City.Required");
        failures[1].GetProperty("message").GetString().Should().Be("A city is required.");
        failures[1].GetProperty("field").GetString().Should().Be("City");
        failures[0].GetProperty("arguments").GetProperty("MaxLength").GetInt32().Should().Be(40);
    }

    [Fact]
    public async Task The_rejected_value_is_never_repeated_back()
    {
        var errors = await ErrorsAsync("{ refuse }");

        errors[0].ToString().Should().NotContain(Failing.RejectedStreet);
    }

    [Fact]
    public async Task A_broken_invariant_names_the_entity_that_reported_it()
    {
        var errors = await ErrorsAsync("{ breakInvariant }");

        var error = errors.Should().ContainSingle().Which;
        Extensions(error).GetProperty("code").GetString().Should().Be("Order.OverCreditLimit");
        Extensions(error).GetProperty("entity").GetString().Should().Be(nameof(Failing));
        Extensions(error).GetProperty("entityId").GetString().Should().Be("ORD_1");
        Extensions(error).GetProperty("arguments").GetProperty("CreditLimit").GetDecimal().Should().Be(1000m);

        var violation = Extensions(error).GetProperty("violations").EnumerateArray().Should().ContainSingle().Which;
        violation.GetProperty("code").GetString().Should().Be("Order.OverCreditLimit");
        violation.GetProperty("entity").GetString().Should().Be(nameof(Failing));
        violation.GetProperty("entityId").GetString().Should().Be("ORD_1");
    }

    [Fact]
    public async Task A_refusal_becomes_one_coded_error_with_kind_and_arguments()
    {
        var errors = await ErrorsAsync("{ refused }");

        var error = errors.Should().ContainSingle().Which;
        error.GetProperty("message").GetString().Should().Be("The gold plan is closed.");
        Extensions(error).GetProperty("code").GetString().Should().Be("subscription.plan-closed");
        Extensions(error).GetProperty("kind").GetString().Should().Be("CONFLICT", "spelled as the schema spells its enum values, HotChocolate's way here");
        Extensions(error).GetProperty("arguments").GetProperty("Plan").GetString().Should().Be("gold");
        Extensions(error).GetProperty("arguments").GetProperty("Seats").GetInt32().Should().Be(3);
        error.GetProperty("path")[0].GetString().Should().Be("refused");
        Extensions(error).TryGetProperty("field", out _).Should().BeFalse("a refusal about the command as a whole names no input");
    }

    [Fact]
    public async Task A_refusal_about_one_input_names_it_where_a_validation_failure_names_its_property()
    {
        var errors = await ErrorsAsync("{ refusedAbout }");

        // A refused query has no payload to carry a RefusalError, so the extension is where a client finds the
        // input: the same extension a validation failure names its property in.
        var error = errors.Should().ContainSingle().Which;
        Extensions(error).GetProperty("code").GetString().Should().Be("subscription.plan-unknown");
        Extensions(error).GetProperty("kind").GetString().Should().Be("INVALID");
        Extensions(error).GetProperty("field").GetString().Should().Be("plan");
        Extensions(error).GetProperty("arguments").GetProperty("Field").GetString().Should().Be("plan", "and the arguments keep it as well");
    }

    [Fact]
    public async Task A_refusal_with_a_field_argument_has_the_field_extension()
    {
        var errors = await ErrorsAsync("{ refusedInput }");

        var error = errors.Should().ContainSingle().Which;
        Extensions(error).GetProperty("code").GetString().Should().Be("subscription.plan-name-invalid");
        Extensions(error).GetProperty("kind").GetString().Should().Be("INVALID");
        Extensions(error).GetProperty("field").GetString().Should().Be("name", "a form puts the message under the input, as it does for a validation failure");
        Extensions(error).GetProperty("arguments").GetProperty("Field").GetString().Should().Be("name", "the argument stays among the arguments");
        Extensions(error).GetProperty("arguments").GetProperty("Max").GetInt32().Should().Be(40);
    }

    [Fact]
    public async Task A_refusal_of_every_way_a_request_may_be_sent_carries_each_way_s_reason_as_an_object()
    {
        var errors = await ErrorsAsync("{ refusedEveryWay }");

        var error = errors.Should().ContainSingle().Which;
        Extensions(error).GetProperty("code").GetString().Should().Be(ToolkitRefusals.Refused);
        Extensions(error).GetProperty("kind").GetString().Should().Be("NOT_PERMITTED");
        var reasons = Extensions(error).GetProperty("arguments").GetProperty(ToolkitRefusals.ReasonsArgument).EnumerateArray().ToList();
        reasons.Select(reason => reason.GetProperty("code").GetString()).Should().Equal("tenancy.operators-only", "tenancy.not-permitted");
        reasons[1].GetProperty("arguments").GetProperty("Permission").GetString().Should().Be("tenancy.seats.manage", "each reason keeps its arguments, written as a refusal's are");
    }

    [Fact]
    public async Task A_registered_localizer_phrases_every_message()
    {
        var errors = await ErrorsAsync("{ refuse breakInvariant refused }", new Upper());

        errors.Select(e => e.GetProperty("message").GetString())
            .Should().OnlyContain(message => message!.StartsWith("LOCALIZED "));
        errors.SelectMany(e => Extensions(e).TryGetProperty("failures", out var failures) ? failures.EnumerateArray().ToList() : new List<JsonElement>())
            .Select(failure => failure.GetProperty("message").GetString())
            .Should().HaveCount(2).And.OnlyContain(message => message!.StartsWith("LOCALIZED "));
    }

    [Fact]
    public async Task Any_other_error_passes_through_untouched()
    {
        var errors = await ErrorsAsync("{ crash }");

        var error = errors.Should().ContainSingle().Which;
        error.GetProperty("message").GetString().Should().Be("Unexpected Execution Error");
    }

    private static async Task<JsonElement[]> ErrorsAsync(string query, IFailureLocalizer? localizer = null)
    {
        var services = new ServiceCollection();
        if (localizer is not null)
        {
            services.AddSingleton(localizer);
        }

        var executor = await services
            .AddGraphQL()
            .AddDDDToolkitErrors()
            .AddQueryType<Failing>()
            .BuildRequestExecutorAsync(cancellationToken: TestContext.Current.CancellationToken);

        var result = await executor.ExecuteAsync(query, TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(result.ToJson());
        return [.. document.RootElement.Clone().GetProperty("errors").EnumerateArray()];
    }

    private static JsonElement Extensions(JsonElement error) => error.GetProperty("extensions");

    /// <summary>Stands in for a real localizer: it only has to prove the filter asked it.</summary>
    private sealed class Upper : IFailureLocalizer
    {
        public string Localize(ValidationError error) => "LOCALIZED " + error.Code;

        public string Localize(InvariantViolation violation) => "LOCALIZED " + violation.Code;

        public string Localize(DTS.DDD.Results.Error error) => "LOCALIZED " + error.Code;
    }
}
