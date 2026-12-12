using Scorecard.Api.Middleware;
using Scorecard.Api.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScorecardProblemDetails();
builder.Services.AddScorecardAuthentication();

var app = builder.Build();

app.UseScorecardProblemDetails();
app.UseAuthentication();
app.UseAuthorization();

await app.RunAsync().ConfigureAwait(false);

/// <summary>Entry point; public so the test host can reference it.</summary>
public partial class Program;
