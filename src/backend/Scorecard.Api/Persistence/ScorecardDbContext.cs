using Microsoft.EntityFrameworkCore;
using Scorecard.Api.Tenancy;

namespace Scorecard.Api.Persistence;

/// <summary>The application's DbContext (snake_case names, docs/conventions.md).</summary>
public class ScorecardDbContext : DbContext
{
    public const string ConnectionStringName = "Scorecard";

    public ScorecardDbContext(DbContextOptions<ScorecardDbContext> options)
        : base(options)
    {
    }

    /// <summary>For contexts that extend this one (tests only).</summary>
    protected ScorecardDbContext(DbContextOptions options)
        : base(options)
    {
    }

    public DbSet<Organization> Organizations => Set<Organization>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Organization>(organization =>
        {
            organization.Property(o => o.Name).HasMaxLength(200);
            organization.Property(o => o.TimeZone).HasMaxLength(64).HasDefaultValue(Organization.DefaultTimeZone);
        });
    }
}
