using Scorecard.Domain.Tenancy;

namespace Scorecard.Domain.Tests.Tenancy;

public class ITenantScopedTests
{
    [Fact]
    public void OrgId_OnContract_IsReadOnlyGuid()
    {
        var property = typeof(ITenantScoped).GetProperty(nameof(ITenantScoped.OrgId));

        Assert.NotNull(property);
        Assert.Equal(typeof(Guid), property.PropertyType);
        Assert.True(property.CanRead);
        Assert.False(property.CanWrite);
    }
}
