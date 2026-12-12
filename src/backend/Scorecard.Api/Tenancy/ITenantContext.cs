namespace Scorecard.Api.Tenancy;

/// <summary>
/// The active organization of the current request. Only the server establishes it (from the session, in a later
/// spec); nothing in a request — URL, body or header — can set or change it (docs/security.md, Kiracı).
/// </summary>
public interface ITenantContext
{
    /// <summary>The active organization, or null when none is established.</summary>
    Guid? OrgId { get; }
}
