using System.Diagnostics;

namespace Scorecard.Api.Middleware;

/// <summary>
/// Errors as RFC 9457 ProblemDetails (docs/conventions.md, Error handling). An unexpected error shows a
/// generic message and the trace id; the detail stays in the log. Every response carries the trace id
/// in the X-Trace-Id header (plan 0001, Risk 7).
/// </summary>
internal static class ProblemDetailsSetup
{
    public const string TraceIdHeader = "X-Trace-Id";

    public static IServiceCollection AddScorecardProblemDetails(this IServiceCollection services) =>
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var problem = context.ProblemDetails;
            problem.Extensions["traceId"] = TraceIdOf(context.HttpContext);
            if (problem.Status is >= StatusCodes.Status500InternalServerError)
            {
                problem.Title = "An unexpected error occurred.";
                problem.Detail = null;
                problem.Extensions.Remove("exception");
                problem.Extensions["code"] = "server.unexpected";
            }
        });

    public static WebApplication UseScorecardProblemDetails(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            context.Response.Headers[TraceIdHeader] = TraceIdOf(context);
            return next(context);
        });
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }

    public static string TraceIdOf(HttpContext context) =>
        Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
}
