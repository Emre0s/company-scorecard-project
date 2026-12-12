using Microsoft.EntityFrameworkCore;
using Scorecard.Api.Persistence;
using Scorecard.Api.Tenancy;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Api.Tests.Tenancy;

/// <summary>
/// The production context plus one tenant-scoped test entity. It extends <see cref="ScorecardDbContext"/>, so the
/// tests exercise the production filter and stamping, not a copy. Its table exists only in test databases
/// (EnsureCreated), never in a production migration.
/// </summary>
internal sealed class ProbeDbContext(DbContextOptions<ProbeDbContext> options, ITenantContext tenant)
    : ScorecardDbContext(options, tenant)
{
    public DbSet<ProbeRecord> ProbeRecords => Set<ProbeRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProbeRecord>().Property(r => r.Name).HasMaxLength(100);
        base.OnModelCreating(modelBuilder);
    }
}

/// <summary>Tenant data for the tests. OrgId is settable so a test can make a record "say" another organization.</summary>
internal sealed class ProbeRecord : ITenantScoped
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid OrgId { get; set; }

    public string Name { get; set; } = string.Empty;
}
