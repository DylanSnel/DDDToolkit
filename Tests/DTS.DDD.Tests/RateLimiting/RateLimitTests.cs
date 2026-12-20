using System.Net;
using DTS.DDD.Abstractions.Access;
using DTS.DDD.Access;
using DTS.DDD.Mediator;
using DTS.DDD.RateLimiting;
using DTS.DDD.Results;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.Tests.RateLimiting;

/// <summary>
/// <c>[RateLimited]</c> with the catalogue of <c>[RateLimits]</c>: one permit per request, per user or per IP address,
/// more permits for a trusted network, and the numbers from configuration.
/// </summary>
public class RateLimitTests
{
    [RateLimits]
    public static class HarborRateLimits
    {
        [FixedWindow(Permits = 3, TrustedPermits = 5, WindowSeconds = 300)]
        public const string PublicLookup = "public-lookup";

        [TokenBucket(Permits = 120, PerSeconds = 60, Burst = 30)]
        public const string AnonymousHttp = "anonymous-http";

        [SlidingWindow(Permits = 10, WindowSeconds = 60, Segments = 6)]
        public const string Search = "search";
    }

    [RateLimits]
    public static class BerthsRateLimits
    {
        [FixedWindow(Permits = 2, WindowSeconds = 300)]
        public const string Booking = "Berths.Booking";
    }

    [RateLimited(BerthsRateLimits.Booking)]
    public sealed record BookBerthCommand(string Berth) : IResultCommand<string>;

    public sealed class BookBerthHandler : IResultCommandHandler<BookBerthCommand, string>
    {
        public ValueTask<Result<string>> Handle(BookBerthCommand command, CancellationToken cancellationToken)
            => ValueTask.FromResult(Result<string>.Success("booked " + command.Berth));
    }

    [RateLimited(HarborRateLimits.PublicLookup)]
    public sealed record GetLoginPolicyQuery(string Email) : IResultQuery<string>;

    public sealed class GetLoginPolicyHandler : IResultQueryHandler<GetLoginPolicyQuery, string>
    {
        public ValueTask<Result<string>> Handle(GetLoginPolicyQuery query, CancellationToken cancellationToken)
            => ValueTask.FromResult(Result<string>.Success("policy of " + query.Email));
    }

    public sealed record ListHarborsQuery : IResultQuery<string>;

    public sealed class ListHarborsHandler : IResultQueryHandler<ListHarborsQuery, string>
    {
        public ValueTask<Result<string>> Handle(ListHarborsQuery query, CancellationToken cancellationToken)
            => ValueTask.FromResult(Result<string>.Success("harbors"));
    }

    private sealed class Caller : ICurrentUserSource, IClientAddress
    {
        public CurrentUserSnapshot? Current { get; set; } = CurrentUserSnapshot.Anonymous;

        public IPAddress? AddressOrNull { get; set; } = IPAddress.Parse("203.0.113.7");
    }

    private static readonly Guid Ada = Guid.Parse("8d1c43a2-7d0e-4b8e-9a61-2a4f1f0c5b11");

    private static (ServiceProvider Provider, Caller Caller) Host(Dictionary<string, string?>? settings = null)
    {
        var caller = new Caller();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings ?? []).Build();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<ICurrentUserSource>(caller)
            .AddSingleton<IClientAddress>(caller)
            .AddCurrentUser()
            .AddDDDToolkitMediator()
            .AddRequestRateLimits(typeof(HarborRateLimits))
            .AddQueryHandler<GetLoginPolicyQuery, Result<string>, GetLoginPolicyHandler>()
            .AddQueryHandler<ListHarborsQuery, Result<string>, ListHarborsHandler>();
        return (services.BuildServiceProvider(validateScopes: true), caller);
    }

    private static async Task<Result<string>> SendAsync<TQuery>(ServiceProvider provider, TQuery query)
        where TQuery : IResultQuery<string>
    {
        await using var scope = provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(query);
    }

    [Fact]
    public async Task A_caller_without_a_sign_in_gets_the_permits_of_the_limit_and_then_a_refusal()
    {
        var (provider, _) = Host();
        await using var _ = provider;

        for (var i = 0; i < 3; i++)
        {
            (await SendAsync(provider, new GetLoginPolicyQuery("ada@harbor.example"))).IsSuccess.Should().BeTrue();
        }

        var refused = await SendAsync(provider, new GetLoginPolicyQuery("ada@harbor.example"));
        refused.IsFailure.Should().BeTrue();
        refused.Error.Code.Should().Be(ToolkitRefusals.RateLimited);
        refused.Error.Should().BeOfType<ConflictError>();
        refused.Error.Arguments.Should().ContainKey("RetryAfter");
        ((int)refused.Error.Arguments["RetryAfter"]!).Should().BeInRange(1, 300);
    }

    [Fact]
    public async Task A_module_adds_its_catalogue_and_a_second_registration_counts_each_request_once()
    {
        var caller = new Caller();
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddSingleton<ICurrentUserSource>(caller)
            .AddSingleton<IClientAddress>(caller)
            .AddCurrentUser()
            .AddDDDToolkitMediator()
            .AddRateLimitCatalogue(typeof(BerthsRateLimits))
            .AddRequestRateLimits(typeof(HarborRateLimits))
            .AddRequestRateLimits()
            .AddRateLimitCatalogue(typeof(BerthsRateLimits))
            .AddCommandHandler<BookBerthCommand, Result<string>, BookBerthHandler>();
        await using var provider = services.BuildServiceProvider(validateScopes: true);

        provider.GetRequiredService<RateLimitCatalogue>().Limits.Keys.Should().BeEquivalentTo("Berths.Booking", "public-lookup", "anonymous-http", "search");

        await using var scope = provider.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        (await sender.Send(new BookBerthCommand("B1"))).IsSuccess.Should().BeTrue();
        (await sender.Send(new BookBerthCommand("B2"))).IsSuccess.Should().BeTrue();
        (await sender.Send(new BookBerthCommand("B3"))).Error.Code.Should().Be(ToolkitRefusals.RateLimited);
    }

    [Fact]
    public async Task A_request_without_the_attribute_takes_no_permit()
    {
        var (provider, _) = Host();
        await using var _ = provider;

        for (var i = 0; i < 10; i++)
        {
            (await SendAsync(provider, new ListHarborsQuery())).IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public async Task Each_IP_address_and_each_user_has_a_counter_of_its_own()
    {
        var (provider, caller) = Host();
        await using var _ = provider;

        for (var i = 0; i < 3; i++)
        {
            (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsSuccess.Should().BeTrue();
        }

        caller.AddressOrNull = IPAddress.Parse("198.51.100.4");
        (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsSuccess.Should().BeTrue();

        caller.AddressOrNull = IPAddress.Parse("203.0.113.7");
        caller.Current = CurrentUserSnapshot.User(Ada);
        (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task An_IPv6_address_counts_per_64_block()
    {
        var (provider, caller) = Host();
        await using var _ = provider;

        foreach (var address in new[] { "2001:db8:1:2::1", "2001:db8:1:2::2", "2001:db8:1:2:ffff::3" })
        {
            caller.AddressOrNull = IPAddress.Parse(address);
            (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsSuccess.Should().BeTrue();
        }

        caller.AddressOrNull = IPAddress.Parse("2001:db8:1:2::4");
        (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task A_caller_from_a_trusted_network_gets_the_trusted_permits()
    {
        var (provider, _) = Host(new() { ["RateLimits:TrustedNetworks:0"] = "203.0.113.0/24" });
        await using var _ = provider;

        for (var i = 0; i < 5; i++)
        {
            (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsSuccess.Should().BeTrue();
        }

        (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsFailure.Should().BeTrue();
    }

    [Fact]
    public async Task System_work_takes_no_permit()
    {
        var (provider, caller) = Host();
        await using var _ = provider;
        caller.Current = CurrentUserSnapshot.System;

        for (var i = 0; i < 10; i++)
        {
            (await SendAsync(provider, new GetLoginPolicyQuery("a@harbor.example"))).IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public void Configuration_changes_the_numbers_of_one_limit()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["RateLimits:public-lookup:Permits"] = "4",
            ["RateLimits:anonymous-http:Burst"] = "50",
        }).Build();

        var catalogue = new RateLimitCatalogue([typeof(HarborRateLimits)], configuration);

        catalogue[HarborRateLimits.PublicLookup].Should().Be(new RateLimit("public-lookup", RateLimitKind.FixedWindow, 4, 5, TimeSpan.FromMinutes(5), 0, 0));
        catalogue[HarborRateLimits.AnonymousHttp].Should().Be(new RateLimit("anonymous-http", RateLimitKind.TokenBucket, 120, 120, TimeSpan.FromMinutes(1), 0, 50));
        catalogue[HarborRateLimits.Search].Kind.Should().Be(RateLimitKind.SlidingWindow);
    }

    [Fact]
    public void A_number_out_of_range_stops_the_catalogue()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["RateLimits:public-lookup:Permits"] = "0",
        }).Build();

        var build = () => new RateLimitCatalogue([typeof(HarborRateLimits)], configuration);

        build.Should().Throw<InvalidOperationException>().WithMessage("*public-lookup*");
    }

    [Fact]
    public void An_entry_of_the_trusted_networks_that_is_no_CIDR_block_stops_the_host()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["RateLimits:TrustedNetworks:0"] = "harbor.example",
        }).Build();

        var build = () => new ConfiguredTrustedNetworks(configuration);

        build.Should().Throw<InvalidOperationException>().WithMessage("*harbor.example*");
    }
}
