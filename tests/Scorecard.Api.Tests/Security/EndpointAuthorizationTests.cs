using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Scorecard.Api.Tests.Infrastructure;

namespace Scorecard.Api.Tests.Security;

/// <summary>AC-3: every endpoint except GET /health rejects an anonymous request; a new one falls under it by itself.</summary>
public sealed class EndpointAuthorizationTests : IClassFixture<ApiFactory>
{
    private const string HealthPath = "/health";
    private readonly ApiFactory _factory;

    public EndpointAuthorizationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task EveryEndpointExceptHealth_RequiresAuthorization()
    {
        using var client = _factory.CreateClient();
        var endpoints = _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        // The fallback policy is what makes a new endpoint protected without it saying so.
        var fallback = await _factory.Services.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync();
        Assert.NotNull(fallback);
        Assert.Contains(fallback.Requirements, r => r is DenyAnonymousAuthorizationRequirement);

        foreach (var endpoint in endpoints)
        {
            var path = "/" + (endpoint.RoutePattern.RawText ?? string.Empty).TrimStart('/');
            var isHealth = string.Equals(path, HealthPath, StringComparison.Ordinal);
            var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            Assert.True(anonymous == isHealth, $"{path}: AllowAnonymous={anonymous}; only {HealthPath} may be anonymous");

            if (isHealth)
            {
                continue;
            }

            var methods = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods;
            var method = methods is { Count: > 0 } ? methods[0] : "GET";
            using var request = new HttpRequestMessage(new HttpMethod(method), Concrete(endpoint));
            using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path} answered {(int)response.StatusCode} to an anonymous request");
        }
    }

    [Fact]
    public async Task Unauthenticated_ProtectedEndpoint_Returns401()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ApiFactory.ProtectedTestPath, UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual("protected", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Null(response.Headers.Location);
    }

    /// <summary>A request path for the endpoint: every route parameter gets a well-formed placeholder value.</summary>
    private static Uri Concrete(RouteEndpoint endpoint)
    {
        var segments = endpoint.RoutePattern.PathSegments.Select(segment => string.Concat(segment.Parts.Select(part => part switch
        {
            Microsoft.AspNetCore.Routing.Patterns.RoutePatternLiteralPart literal => literal.Content,
            Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart => "0194b9b8-0000-7000-8000-000000000001",
            Microsoft.AspNetCore.Routing.Patterns.RoutePatternSeparatorPart separator => separator.Content,
            _ => string.Empty,
        })));
        return new Uri("/" + string.Join('/', segments), UriKind.Relative);
    }
}
