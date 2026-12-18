using System.Text;
using System.Text.Json;
using DTS.DDD.Results;
using FluentAssertions;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types.Relay;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Tests;

/// <summary>
/// <c>AddDDDToolkitErrors()</c> and a <c>[NodeResolver]</c> that returns a <see cref="Result{T}"/>: <c>node</c> and
/// <c>nodes</c> answer the value of a success, and a failure is null with a coded GraphQL error.
/// </summary>
public sealed class ResultNodeResolverTests
{
    [Fact]
    public async Task Node_answers_the_value_of_a_success()
    {
        using var answer = await RunAsync($$"""{ node(id: "{{IdOf(1)}}") { id ... on Locker { label } } }""");

        answer.RootElement.TryGetProperty("errors", out _).Should().BeFalse();
        answer.RootElement.GetProperty("data").GetProperty("node").GetProperty("label").GetString().Should().Be("Locker 1");
    }

    [Fact]
    public async Task Node_answers_null_and_the_code_of_a_failure()
    {
        using var answer = await RunAsync($$"""{ node(id: "{{IdOf(404)}}") { id } }""");

        answer.RootElement.GetProperty("data").GetProperty("node").ValueKind.Should().Be(JsonValueKind.Null);
        var extensions = answer.RootElement.GetProperty("errors")[0].GetProperty("extensions");
        extensions.GetProperty("code").GetString().Should().Be("locker.not-found");
        extensions.GetProperty("kind").GetString().Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Node_answers_an_unexpected_failure_as_an_error()
    {
        using var answer = await RunAsync($$"""{ node(id: "{{IdOf(500)}}") { id } }""");

        answer.RootElement.GetProperty("data").GetProperty("node").ValueKind.Should().Be(JsonValueKind.Null);
        var extensions = answer.RootElement.GetProperty("errors")[0].GetProperty("extensions");
        extensions.GetProperty("code").GetString().Should().Be("locker.store-down");
        extensions.GetProperty("kind").GetString().Should().Be("UNEXPECTED");
    }

    [Fact]
    public async Task Nodes_answers_each_success_and_each_failure()
    {
        using var answer = await RunAsync($$"""{ nodes(ids: ["{{IdOf(1)}}", "{{IdOf(404)}}"]) { id } }""");

        var nodes = answer.RootElement.GetProperty("data").GetProperty("nodes");
        nodes[0].GetProperty("id").GetString().Should().Be(IdOf(1));
        nodes[1].ValueKind.Should().Be(JsonValueKind.Null);
        answer.RootElement.GetProperty("errors")[0].GetProperty("extensions").GetProperty("code").GetString()
            .Should().Be("locker.not-found");
    }

    private static string IdOf(int id) => Convert.ToBase64String(Encoding.UTF8.GetBytes($"Locker:{id}"));

    private static async Task<JsonDocument> RunAsync(string query)
    {
        var executor = await new ServiceCollection()
            .AddGraphQL()
            .AddDDDToolkitTypes()
            .AddDDDToolkitErrors()
            .AddGlobalObjectIdentification()
            .AddType<Locker>()
            .AddQueryType<LockerQueries>()
            .BuildRequestExecutorAsync(cancellationToken: TestContext.Current.CancellationToken);
        var result = await executor.ExecuteAsync(query, TestContext.Current.CancellationToken);
        return JsonDocument.Parse(result.ToJson());
    }

    /// <summary>A locker of the sample's harbor office, as a Relay node.</summary>
    [Node]
    public sealed record Locker(int Id, string Label)
    {
        /// <summary>Locker 404 does not exist. Locker 500 stands for a store that is down.</summary>
        [NodeResolver]
        public static Task<Result<Locker>> GetAsync(int id)
            => Task.FromResult<Result<Locker>>(id switch
            {
                404 => new NotFoundError("locker.not-found", "No such locker."),
                500 => new UnexpectedError("locker.store-down", "The locker store is down."),
                _ => new Locker(id, $"Locker {id}"),
            });
    }

    public sealed class LockerQueries
    {
        public Locker GetFirstLocker() => new(1, "Locker 1");
    }
}
