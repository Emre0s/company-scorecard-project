namespace Scorecard.Api.Tenancy;

/// <summary>Tenant data was read or written without an active organization: fail closed, never an empty result (Req 3).</summary>
public sealed class TenantContextMissingException : InvalidOperationException
{
    public TenantContextMissingException()
        : base("No active organization: tenant data cannot be accessed.")
    {
    }

    public TenantContextMissingException(string message)
        : base(message)
    {
    }

    public TenantContextMissingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
