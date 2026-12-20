using DTS.DDD.AspNetCore.Bff.Tests.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DTS.DDD.AspNetCore.Bff.Tests;

/// <summary>The <c>signInLimit</c> parameter of <c>MapBff</c>.</summary>
public sealed class BffRateLimitTests
{
    [Fact]
    public void With_signInLimit_MapBff_limits_only_the_callback()
    {
        var endpoints = EndpointsOf(app => app.MapBff(signInLimit: "sign-in"));

        endpoints.Where(endpoint => endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == "sign-in")
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .Should().Equal("/bff/callback");
        endpoints.Should().HaveCount(4);
    }

    [Fact]
    public void Without_signInLimit_MapBff_limits_no_endpoint()
    {
        var endpoints = EndpointsOf(app => app.MapBff());

        endpoints.Should().NotContain(endpoint => endpoint.Metadata.GetMetadata<EnableRateLimitingAttribute>() != null);
    }

    [Fact]
    public void An_empty_signInLimit_throws()
    {
        var act = () => EndpointsOf(app => app.MapBff(signInLimit: " "));

        act.Should().Throw<ArgumentException>();
    }

    private static List<RouteEndpoint> EndpointsOf(Action<WebApplication> map)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton<IBffTokenProvider>(new FakeTokenProvider());
        builder.Services.AddBff();
        var app = builder.Build();
        map(app);

        return [.. ((IEndpointRouteBuilder)app).DataSources.SelectMany(source => source.Endpoints).OfType<RouteEndpoint>()];
    }
}
