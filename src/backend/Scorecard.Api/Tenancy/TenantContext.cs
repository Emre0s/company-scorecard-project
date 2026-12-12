namespace Scorecard.Api.Tenancy;

/// <summary>
/// Scoped per request. <see cref="Establish"/> is internal: only server code sets the organization, once.
/// Spec 0001 has no session, so only tests establish it.
/// </summary>
public sealed class TenantContext : ITenantContext
{
    public Guid? OrgId { get; private set; }

    internal void Establish(Guid orgId)
    {
        if (orgId == Guid.Empty)
        {
            throw new ArgumentException("An organization id is required.", nameof(orgId));
        }

        if (OrgId is { } current && current != orgId)
        {
            throw new InvalidOperationException("The tenant context is already established for another organization.");
        }

        OrgId = orgId;
    }
}
