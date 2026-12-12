using Scorecard.Api.Persistence;

namespace Scorecard.Api.Health;

/// <summary>
/// GET /health — the one named exception to default deny (docs/security.md). The body holds the statuses only:
/// no version, host name, connection data or error detail (Req 1, AC-1, AC-2). The trace id travels in the
/// X-Trace-Id header, not in the body (plan 0001, Risk 7).
/// </summary>
internal static class HealthEndpoints
{
    public const string Ok = "ok";
    public const string Unavailable = "unavailable";

    public static IServiceCollection AddScorecardHealth(this IServiceCollection services) =>
        services.AddScoped(provider => new DatabaseHealthCheck(
            provider.GetRequiredService<ScorecardDbContext>().Database.CanConnectAsync,
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<ILogger<DatabaseHealthCheck>>()));

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health", GetHealthAsync).AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> GetHealthAsync(DatabaseHealthCheck database, CancellationToken cancellationToken)
    {
        var databaseUp = await database.IsAvailableAsync(cancellationToken).ConfigureAwait(false);
        var overall = databaseUp ? Ok : Unavailable;
        var body = new HealthResponse(overall, new HealthComponents(Ok, databaseUp ? Ok : Unavailable));
        return Results.Json(body, statusCode: databaseUp ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    }

    internal sealed record HealthResponse(string Status, HealthComponents Components);

    internal sealed record HealthComponents(string Api, string Database);
}
