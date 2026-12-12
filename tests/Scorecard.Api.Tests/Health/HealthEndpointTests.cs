using System.Net;
using System.Text.Json;
using Scorecard.Api.Tests.Infrastructure;

namespace Scorecard.Api.Tests.Health;

/// <summary>AC-1, AC-2: GET /health against a real PostgreSQL, without a session.</summary>
[Collection(PostgresGroup.Name)]
[Trait(Categories.Name, Categories.Integration)]
public sealed class HealthEndpointTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Health_DatabaseUp_ReturnsOkWithoutDetails()
    {
        using var factory = new ApiFactory { ConnectionString = postgres.ConnectionString };
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertStatusesOnly(body, overall: "ok", api: "ok", database: "ok");
        Assert.True(response.Headers.Contains("X-Trace-Id"));
    }

    [Fact]
    public async Task Health_DatabaseDown_Returns503Unavailable()
    {
        // A closed port on this host: the server refuses at once, as a stopped database does.
        using var factory = new ApiFactory { ConnectionString = "Host=127.0.0.1;Port=1;Username=scorecard;Password=not-a-secret;Timeout=1" };
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        AssertStatusesOnly(body, overall: "unavailable", api: "ok", database: "unavailable");
        Assert.DoesNotContain("127.0.0.1", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", body, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The body is exactly {status, components:{api, database}} — nothing else (no version, host, connection, error).</summary>
    private static void AssertStatusesOnly(string body, string overall, string api, string database)
    {
        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;
        Assert.Equal(["components", "status"], root.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(overall, root.GetProperty("status").GetString());

        var components = root.GetProperty("components");
        Assert.Equal(["api", "database"], components.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
        Assert.Equal(api, components.GetProperty("api").GetString());
        Assert.Equal(database, components.GetProperty("database").GetString());
    }
}
