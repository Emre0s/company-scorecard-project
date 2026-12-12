using Microsoft.EntityFrameworkCore;
using Scorecard.Api.Health;
using Scorecard.Api.Middleware;
using Scorecard.Api.Persistence;
using Scorecard.Api.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScorecardProblemDetails();
builder.Services.AddScorecardAuthentication();
builder.Services.AddDbContext<ScorecardDbContext>(options => options
    .UseNpgsql(builder.Configuration.GetConnectionString(ScorecardDbContext.ConnectionStringName))
    .UseSnakeCaseNamingConvention());
builder.Services.AddScorecardHealth();

var app = builder.Build();

app.UseScorecardProblemDetails();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();

await app.RunAsync().ConfigureAwait(false);

/// <summary>Entry point; public so the test host can reference it.</summary>
public partial class Program;
