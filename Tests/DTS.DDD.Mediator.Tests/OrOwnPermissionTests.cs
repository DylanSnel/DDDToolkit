using DTS.DDD.Abstractions.Access;
using DTS.DDD.Access;
using DTS.DDD.Mediator.Tests.Infrastructure;
using DTS.DDD.Mediator.Tests.Requests;
using DTS.DDD.Results;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Mediator.Tests;

/// <summary>
/// The generated access behavior of a request with <c>[OrOwn]</c> beside an attribute of a package that has
/// <c>IsPermission = true</c>.
/// </summary>
public sealed class OrOwnPermissionTests
{
    private static readonly Guid Ada = Guid.NewGuid();
    private static readonly Guid Leo = Guid.NewGuid();

    [Fact]
    public async Task A_caller_without_the_permission_gets_the_refusal_for_the_value_of_another_user()
    {
        using var host = Host();

        var send = () => SendAsync(host, Leo);

        (await send.Should().ThrowAsync<ErrorException>()).Which.Error.Code.Should().Be(ToolkitRefusals.Refused);
        host.StepLog.InOrder.Should().Equal("listed");
    }

    [Fact]
    public async Task A_caller_without_the_permission_passes_for_their_own_value()
    {
        using var host = Host();

        (await SendAsync(host, Ada)).Should().Be(2);
    }

    [Fact]
    public async Task A_caller_with_the_permission_passes_for_the_value_of_another_user()
    {
        using var host = Host(BasketPermissions.Read);

        (await SendAsync(host, Leo)).Should().Be(2);
    }

    private static TestHost Host(params string[] permissions) => new(register: services =>
    {
        services.AddSingleton<ICurrentUser>(new CurrentUser(source: new SignedInAs(Ada)));
        services.AddSingleton(new CallerPermissions(permissions));
        services.AddAccessCheck<IBasketRequest, PermissionCheck>();
    });

    private static async Task<int> SendAsync(TestHost host, Guid user)
    {
        using var scope = host.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CountBasketsQuery(user), TestContext.Current.CancellationToken);
    }

    private sealed class SignedInAs(Guid user) : ICurrentUserSource
    {
        public CurrentUserSnapshot? Current => CurrentUserSnapshot.User(user);
    }
}
