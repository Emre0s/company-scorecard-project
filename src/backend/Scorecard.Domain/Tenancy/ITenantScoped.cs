namespace Scorecard.Domain.Tenancy;

/// <summary>
/// Marks tenant data: every implementing entity belongs to exactly one organization.
/// The organization is stamped by the persistence layer from the server-side tenant context,
/// never taken from the request (docs/security.md, Kiracı).
/// </summary>
public interface ITenantScoped
{
    Guid OrgId { get; }
}
