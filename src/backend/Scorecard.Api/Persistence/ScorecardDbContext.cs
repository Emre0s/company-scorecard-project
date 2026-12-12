using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Scorecard.Api.Tenancy;
using Scorecard.Domain.Tenancy;

namespace Scorecard.Api.Persistence;

/// <summary>
/// The application's DbContext (snake_case names, docs/conventions.md). Tenant isolation (FD-5, Req 3):
/// every <see cref="ITenantScoped"/> entity gets a global query filter on the active organization by convention;
/// without an active organization reads and writes of tenant data throw; added records are stamped with the
/// active organization; an update or delete that moves a record to, or touches one of, another organization throws.
/// The query filter never reaches SaveChanges' UPDATE/DELETE, so OrgId is also a concurrency token: the statement
/// carries <c>AND org_id = @original</c>, and a stub claiming the active organization for another organization's key
/// affects no row and throws <see cref="DbUpdateConcurrencyException"/> (review H-1).
/// </summary>
public class ScorecardDbContext : DbContext
{
    public const string ConnectionStringName = "Scorecard";
    public const string TenantFilterName = "tenant";

    private readonly ITenantContext _tenant;

    public ScorecardDbContext(DbContextOptions<ScorecardDbContext> options, ITenantContext tenant)
        : base(options) => _tenant = tenant;

    /// <summary>For contexts that extend this one (tests only).</summary>
    protected ScorecardDbContext(DbContextOptions options, ITenantContext tenant)
        : base(options) => _tenant = tenant;

    public DbSet<Organization> Organizations => Set<Organization>();

    /// <summary>Read by the query filter at execution time; throws when no organization is active (fail closed).</summary>
    internal Guid CurrentOrgId => _tenant.OrgId ?? throw new TenantContextMissingException();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyTenantRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyTenantRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Contexts that extend this one configure their entities first, then call this.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.Entity<Organization>(organization =>
        {
            organization.Property(o => o.Name).HasMaxLength(200);
            organization.Property(o => o.TimeZone).HasMaxLength(64).HasDefaultValue(Organization.DefaultTimeZone);
        });

        ApplyTenantFilters(modelBuilder);
    }

    private void ApplyTenantFilters(ModelBuilder modelBuilder)
    {
        var tenantEntities = modelBuilder.Model.GetEntityTypes()
            .Where(t => t.BaseType is null && typeof(ITenantScoped).IsAssignableFrom(t.ClrType))
            .ToList();

        foreach (var entityType in tenantEntities)
        {
            var record = Expression.Parameter(entityType.ClrType, "record");
            var sameOrg = Expression.Equal(
                Expression.Property(record, nameof(ITenantScoped.OrgId)),
                Expression.Property(Expression.Constant(this), nameof(CurrentOrgId)));

            var entity = modelBuilder.Entity(entityType.ClrType);
            entity.HasQueryFilter(TenantFilterName, Expression.Lambda(sameOrg, record));
            entity.HasIndex(nameof(ITenantScoped.OrgId));
            entity.Property(nameof(ITenantScoped.OrgId)).IsConcurrencyToken();
        }
    }

    private void ApplyTenantRules()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantScoped>())
        {
            var orgId = entry.Property(nameof(ITenantScoped.OrgId));
            switch (entry.State)
            {
                case EntityState.Added:
                    // Whatever the record says, it belongs to the active organization (AC-5).
                    orgId.CurrentValue = CurrentOrgId;
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    // Compared by value, not IsModified: Update() marks an unchanged OrgId modified too (review L-2).
                    // A value that merely claims the active organization is caught by the OrgId concurrency token.
                    var active = CurrentOrgId;
                    if (!Equals(orgId.CurrentValue, orgId.OriginalValue) || !Equals(orgId.OriginalValue, active))
                    {
                        throw new InvalidOperationException("A tenant record cannot be moved to, or changed in, another organization.");
                    }

                    break;
                case EntityState.Detached:
                case EntityState.Unchanged:
                default:
                    break;
            }
        }
    }
}
