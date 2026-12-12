using Microsoft.EntityFrameworkCore;
using NetArchTest.Rules;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Api.Tests.Architecture;

/// <summary>
/// FD-1…FD-5 (docs/architecture.md, Forbidden dependencies). Rules are written over module names,
/// so a module added later falls under them without editing this file (AC-7).
/// </summary>
public class ArchitectureTests
{
    /// <summary>Modules of docs/architecture.md; each lives under Scorecard.Domain.&lt;M&gt; and Scorecard.Api.&lt;M&gt;.</summary>
    private static readonly string[] Modules =
        ["Tenancy", "Customers", "Quotes", "Jobs", "Expenses", "Targets", "Scorecard", "Import", "Audit"];

    private static readonly System.Reflection.Assembly DomainAssembly = typeof(ITenantScoped).Assembly;
    private static readonly System.Reflection.Assembly ApiAssembly = typeof(Program).Assembly;

    /// <summary>Calls that write data through EF Core (FD-3, FD-4).</summary>
    private static readonly string[] WriteMethods =
        ["SaveChanges", "SaveChangesAsync", "Add", "AddAsync", "AddRange", "AddRangeAsync", "Update", "UpdateRange",
         "Remove", "RemoveRange", "Attach", "AttachRange", "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete",
         "ExecuteDeleteAsync", "ExecuteSql", "ExecuteSqlAsync", "ExecuteSqlRaw", "ExecuteSqlRawAsync",
         "ExecuteSqlInterpolated", "ExecuteSqlInterpolatedAsync"];

    [Fact]
    public void FD1_DomainHasNoInfrastructureDependency()
    {
        var result = Types.InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny("Scorecard.Api", "Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe("FD-1", result.FailingTypeNames));
    }

    [Fact]
    public void FD2_ModuleInternalsAreNotUsedByOtherModules()
    {
        var violations = new List<string>();
        foreach (var assembly in new[] { DomainAssembly, ApiAssembly })
        {
            var root = assembly.GetName().Name!;
            foreach (var module in Modules)
            {
                var result = Types.InAssembly(assembly)
                    .That().DoNotResideInNamespace($"{root}.{module}")
                    .ShouldNot().HaveDependencyOnAny($"Scorecard.Domain.{module}.Internal", $"Scorecard.Api.{module}.Internal")
                    .GetResult();
                violations.AddRange((result.FailingTypeNames ?? []).Select(t => $"{t} uses {module}.Internal"));
            }
        }

        Assert.True(violations.Count == 0, Describe("FD-2", violations));
    }

    [Fact]
    public void FD3_ScorecardModuleNeverWrites()
    {
        var violations = WriteCallsFrom(ApiAssembly, "Scorecard.Api.Scorecard");

        Assert.True(violations.Count == 0, Describe("FD-3", violations));
    }

    [Fact]
    public void FD4_ImportNeverWritesTablesDirectly()
    {
        var writes = WriteCallsFrom(ApiAssembly, "Scorecard.Api.Import");
        var dbAccess = Types.InAssembly(ApiAssembly)
            .That().ResideInNamespace("Scorecard.Api.Import")
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Scorecard.Api.Persistence")
            .GetResult();
        var violations = writes.Concat(dbAccess.FailingTypeNames ?? []).ToList();

        Assert.True(violations.Count == 0, Describe("FD-4", violations));
    }

    [Fact]
    public void FD5_NoQueryFilterBypassOutsideScorecard()
    {
        var calls = new[] { DomainAssembly, ApiAssembly }.SelectMany(a => IlScanner.Calls(a.Location)).ToList();
        var violations = QueryFilterBypasses(calls).Select(c => c.ToString()).ToList();

        Assert.True(violations.Count == 0, Describe("FD-5", violations));
    }

    [Fact]
    public void FD5_Scanner_FindsBypassesInCompiledCode()
    {
        // The scanner itself is proven against this test assembly, where Violations below holds every forbidden call.
        var calls = IlScanner.Calls(typeof(ArchitectureTests).Assembly.Location);
        var found = QueryFilterBypasses(calls).Where(c => c.CallerType == typeof(Violations).FullName).Select(c => c.CalleeMethod).ToHashSet();

        Assert.Contains("IgnoreQueryFilters", found);
        Assert.Contains("FromSqlRaw", found);
        Assert.Contains("SqlQueryRaw", found);
        Assert.Contains("ExecuteSqlRaw", found);
    }

    [Fact]
    public void FD3_Scanner_FindsWritesInAsyncCode()
    {
        var calls = IlScanner.Calls(typeof(ArchitectureTests).Assembly.Location);
        var found = calls.Where(c => c.CallerType == typeof(Violations).FullName && IsWrite(c)).Select(c => c.CalleeMethod).ToHashSet();

        Assert.Contains("SaveChangesAsync", found);
        Assert.Contains("Add", found);
    }

    /// <summary>
    /// FD-5: IgnoreQueryFilters and raw SQL writes (ExecuteSql*) anywhere; raw SQL reads outside Scorecard.
    /// ExecuteSql* is allowed nowhere — outside Scorecard it is raw SQL, inside it a write (FD-3) (review M-1).
    /// </summary>
    private static IEnumerable<CallSite> QueryFilterBypasses(IEnumerable<CallSite> calls) =>
        calls.Where(c =>
            c.CalleeMethod == "IgnoreQueryFilters"
            || c.CalleeMethod.StartsWith("ExecuteSql", StringComparison.Ordinal)
            || ((c.CalleeMethod.StartsWith("FromSql", StringComparison.Ordinal) || c.CalleeMethod.StartsWith("SqlQuery", StringComparison.Ordinal))
                && !InNamespace(c.CallerNamespace, "Scorecard.Api.Scorecard")));

    private static List<string> WriteCallsFrom(System.Reflection.Assembly assembly, string moduleNamespace) =>
        IlScanner.Calls(assembly.Location)
            .Where(c => InNamespace(c.CallerNamespace, moduleNamespace) && IsWrite(c))
            .Select(c => c.ToString())
            .ToList();

    private static bool IsWrite(CallSite call) =>
        WriteMethods.Contains(call.CalleeMethod, StringComparer.Ordinal)
        && call.CalleeType.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal);

    private static bool InNamespace(string ns, string prefix) =>
        ns == prefix || ns.StartsWith(prefix + ".", StringComparison.Ordinal);

    private static string Describe(string rule, IEnumerable<string>? violations) =>
        $"{rule} violated by: {string.Join(", ", violations ?? [])}";

    /// <summary>Entity used only by Violations.</summary>
    private sealed class Row
    {
        public int Id { get; set; }
    }

    /// <summary>Test-only code holding every forbidden call; never executed, only scanned.</summary>
    private sealed class Violations(DbContext db)
    {
        public IQueryable<Row> Bypass() => db.Set<Row>().IgnoreQueryFilters();

        public IQueryable<Row> Raw() => db.Set<Row>().FromSqlRaw("SELECT 1");

        public IQueryable<int> RawScalar() => db.Database.SqlQueryRaw<int>("SELECT 1");

        public int RawWrite() => db.Database.ExecuteSqlRaw("DELETE FROM rows");

        public async Task WriteAsync(Row row)
        {
            db.Add(row);
            await db.SaveChangesAsync().ConfigureAwait(false);
        }
    }
}
