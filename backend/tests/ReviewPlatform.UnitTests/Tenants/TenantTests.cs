using ReviewPlatform.Domain.Tenants;

namespace ReviewPlatform.UnitTests.Tenants;

public sealed class TenantTests
{
    [Fact]
    public void Constructor_NormalizesSlugAndActivatesTenant()
    {
        var now = DateTimeOffset.Parse("2026-08-22T10:00:00Z");

        var tenant = new Tenant(Guid.NewGuid(), "  Brew Group  ", "  BREW-GROUP  ", now);

        Assert.Equal("Brew Group", tenant.Name);
        Assert.Equal("brew-group", tenant.Slug);
        Assert.True(tenant.IsActive);
        Assert.Equal(now, tenant.CreatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsMissingName(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            new Tenant(Guid.NewGuid(), name, "valid-slug", DateTimeOffset.UtcNow));
    }
}
