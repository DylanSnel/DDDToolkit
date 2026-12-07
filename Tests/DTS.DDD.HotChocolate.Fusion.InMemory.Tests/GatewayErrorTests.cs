using System.Text.Json;
using DTS.DDD.Exceptions;
using DTS.DDD.HotChocolate.Fusion.InMemory.Tests.Infrastructure;
using DTS.DDD.Validation;
using FluentAssertions;
using HotChocolate;
using HotChocolate.Types;
using Xunit;

namespace DTS.DDD.HotChocolate.Fusion.InMemory.Tests;

/// <summary>Errors of a source schema as the in-memory gateway passes them on to the client.</summary>
public sealed class GatewayErrorTests
{
    [Fact]
    public async Task An_invalid_value_with_two_failures_reaches_the_client_with_both_failures()
    {
        await using var host = await GatewayHost.StartAsync(builder =>
        {
            builder.Services.AddGraphQLServer("catalog").AddSourceSchemaDefaults().AddDDDToolkitErrors().AddQueryType<RefusingQuery>(q => q.Name("Query"));
        });

        var body = await host.PostAsync("{ refuse }");

        var error = body.GetProperty("errors").EnumerateArray().Should().ContainSingle("the gateway answered {0}", body.ToString()).Which;
        error.GetProperty("extensions").GetProperty("failures").EnumerateArray()
            .Select(failure => failure.GetProperty("code").GetString())
            .Should().Equal(["street.too-long", "city.required"], "the gateway keeps one error per path, and that error lists both failures");
    }

    public sealed class RefusingQuery
    {
        public string Refuse() => throw new InvalidValueObjectException(
            typeof(RefusingQuery),
            [
                new ValidationError("A street is at most 40 characters.", "Street", "street.too-long"),
                new ValidationError("A city is required.", "City", "city.required"),
            ]);
    }
}
