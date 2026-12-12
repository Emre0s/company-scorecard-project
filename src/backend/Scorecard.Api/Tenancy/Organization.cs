namespace Scorecard.Api.Tenancy;

/// <summary>An organization (kurum) — the tenant itself, so not tenant-scoped data.</summary>
public sealed class Organization
{
    public const string DefaultTimeZone = "Europe/Istanbul";

    public Organization(Guid id, string name, string timeZone)
    {
        Id = id;
        Name = name;
        TimeZone = timeZone;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; }

    public string TimeZone { get; private set; }
}
