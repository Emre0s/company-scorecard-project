using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Scorecard.Api.Tests.Infrastructure;

/// <summary>
/// The API in a test host: fixed clock (FakeTimeProvider), tr-TR culture, Europe/Istanbul time zone.
/// Without a connection string it never reaches a database (fast profile); integration tests pass one.
/// Also maps GET /_test/protected — a stand-in for "an endpoint added later" (AC-3); it exists only here.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ProtectedTestPath = "/_test/protected";

    public static readonly DateTimeOffset Now = new(2026, 12, 12, 9, 30, 0, TimeSpan.Zero);

    public ApiFactory()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");
    }

    public FakeTimeProvider Clock { get; } = CreateClock();

    /// <summary>Set before the first client is created; null keeps the host away from any database.</summary>
    public string? ConnectionString { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // Never a real database unless a test asks for one: an unroutable address fails fast.
        builder.UseSetting("ConnectionStrings:Scorecard", ConnectionString ?? "Host=invalid.invalid;Port=1;Timeout=1");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IStartupFilter, ProtectedTestEndpointFilter>();
        });
    }

    private static FakeTimeProvider CreateClock()
    {
        var clock = new FakeTimeProvider(Now);
        clock.SetLocalTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));
        return clock;
    }

    /// <summary>
    /// Puts GET /_test/protected in front of the app, behind the app's own authentication and
    /// authorization services (its schemes and fallback policy), and adds no authorization metadata:
    /// it is protected only if the default deny holds.
    /// </summary>
    private sealed class ProtectedTestEndpointFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            // Only this path branches off; every other request goes through the app's pipeline untouched.
            app.MapWhen(context => context.Request.Path == ProtectedTestPath, branch =>
            {
                branch.UseRouting();
                branch.UseAuthentication();
                branch.UseAuthorization();
                branch.UseEndpoints(endpoints => endpoints.MapGet(ProtectedTestPath, () => Results.Text("protected")));
            });
            next(app);
        };
    }
}
