using System.Text.Json;
using DTS.DDD.ExampleLibrary.Common.ValueObjects;
using DTS.DDD.ExampleLibrary.GraphQl;
using DTS.DDD.HotChocolate.Tests.Domain;
using DTS.DDD.HotChocolate.Tests.GraphQl;
using FluentAssertions;
using HotChocolate;
using HotChocolate.Execution;
using HotChocolate.Types;
using HotChocolate.Types.Relay;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.HotChocolate.Tests;

/// <summary>
/// <c>AddDDDToolkitNodeIds()</c> publishes each member over a toolkit identifier as a Relay node id of the type that the
/// identifier names: a <c>BasketId</c> becomes an <c>ID</c> of type <c>Basket</c>.
/// </summary>
public class IdentifierNodeIdTests
{
    private static readonly BasketId First = BasketId.Create(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static readonly BasketId Second = BasketId.Create(Guid.Parse("22222222-2222-2222-2222-222222222222"));

    [Fact]
    public async Task Fields_arguments_and_input_fields_over_an_identifier_print_as_ID()
    {
        var schema = (await ExecutorAsync()).Schema.ToString();

        schema.Should().Contain("previous: ID\n");
        schema.Should().Contain("basket(basket: ID!): Basket");
        schema.Should().Contain("baskets(baskets: [ID!]!): [Basket!]!");
        schema.Should().Contain("basket: ID!\n");
        schema.Should().Contain("describePet(id: ID!): String!");
    }

    [Fact]
    public async Task A_field_over_an_identifier_writes_the_node_id_that_node_reads()
    {
        var data = await DataAsync("{ second { previous } }");
        var previous = data.GetProperty("second").GetProperty("previous").GetString()!;

        previous.Should().Be(await IdOfAsync("first"));
        var node = await DataAsync($$"""{ node(id: "{{previous}}") { id } }""");
        node.GetProperty("node").GetProperty("id").GetString().Should().Be(previous);
    }

    [Fact]
    public async Task An_argument_over_an_identifier_receives_the_identifier_in_the_node_id()
    {
        var first = await IdOfAsync("first");
        var second = await IdOfAsync("second");

        var data = await DataAsync($$"""{ baskets(baskets: ["{{second}}", "{{first}}"]) { id } }""");

        data.GetProperty("baskets").EnumerateArray().Select(basket => basket.GetProperty("id").GetString())
            .Should().Equal(second, first);
    }

    [Fact]
    public async Task An_input_field_over_an_identifier_receives_the_identifier_in_the_node_id()
    {
        var first = await IdOfAsync("first");

        var data = await DataAsync($$"""{ pick(choice: { basket: "{{first}}" }) { id } }""");

        data.GetProperty("pick").GetProperty("id").GetString().Should().Be(first);
    }

    [Fact]
    public async Task An_argument_refuses_the_node_id_of_another_type()
    {
        var pet = await DataAsync("{ pet { id } }");
        var petId = pet.GetProperty("pet").GetProperty("id").GetString();

        var result = await RawAsync($$"""{ basket(basket: "{{petId}}") { id } }""");

        result.TryGetProperty("errors", out var errors).Should().BeTrue();
        errors.GetArrayLength().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task An_argument_with_its_own_ID_attribute_keeps_its_node_type()
    {
        var pet = await DataAsync("{ pet { id } }");
        var petId = pet.GetProperty("pet").GetProperty("id").GetString();

        var data = await DataAsync($$"""{ describePet(id: "{{petId}}") }""");

        data.GetProperty("describePet").GetString().Should().Be(TestData.Cat.ToString());
    }

    private static ValueTask<IRequestExecutor> ExecutorAsync()
        => new ServiceCollection()
            .AddGraphQL()
            .AddDDDToolkitTypes()
            .AddDDDToolkitNodeIds()
            .AddGlobalObjectIdentification()
            .AddCommonGraphQlRuntimeBindings()
            .AddGraphQlTestsGraphQlRuntimeBindings()
            .AddType<CartType>()
            .AddType<NodeIdTests.PetType>()
            .AddQueryType<CartQuery>()
            .BuildRequestExecutorAsync(cancellationToken: TestContext.Current.CancellationToken);

    private static async Task<string> IdOfAsync(string field)
        => (await DataAsync($"{{ {field} {{ id }} }}")).GetProperty(field).GetProperty("id").GetString()!;

    private static async Task<JsonElement> DataAsync(string query)
    {
        var root = await RawAsync(query);
        root.TryGetProperty("errors", out var errors).Should().BeFalse(errors.ToString());
        return root.GetProperty("data").Clone();
    }

    private static async Task<JsonElement> RawAsync(string query)
    {
        var executor = await ExecutorAsync();
        var result = await executor.ExecuteAsync(query, TestContext.Current.CancellationToken);
        using var document = JsonDocument.Parse(result.ToJson());
        return document.RootElement.Clone();
    }

    public sealed record Cart(BasketId Id, BasketId? Previous);

    public sealed record Choice(BasketId Basket);

    public sealed class CartQuery
    {
        private static readonly Dictionary<BasketId, Cart> Carts = new()
        {
            [First] = new Cart(First, null),
            [Second] = new Cart(Second, First),
        };

        public Cart GetFirst() => Carts[First];

        public Cart GetSecond() => Carts[Second];

        public Cart? GetBasket(BasketId basket) => Carts.GetValueOrDefault(basket);

        public IReadOnlyList<Cart> GetBaskets(IReadOnlyList<BasketId> baskets) => [.. baskets.Select(id => Carts[id])];

        public Cart GetPick(Choice choice) => Carts[choice.Basket];

        public NodeIdTests.Pet GetPet() => NodeIdTests.NodeQuery.Tibbles;

        public string DescribePet([ID<NodeIdTests.Pet>] CatId id) => id.ToString();

        internal static Cart? Find(BasketId id) => Carts.GetValueOrDefault(id);
    }

    public sealed class CartType : ObjectType<Cart>
    {
        protected override void Configure(IObjectTypeDescriptor<Cart> descriptor)
            => descriptor.Name("Basket").ImplementsNode().IdField(cart => cart.Id)
                .ResolveNode((_, id) => Task.FromResult(CartQuery.Find(id)));
    }
}
