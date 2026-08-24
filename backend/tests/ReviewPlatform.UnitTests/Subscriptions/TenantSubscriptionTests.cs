using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Domain.Tenants;

namespace ReviewPlatform.UnitTests.Subscriptions;

public sealed class TenantSubscriptionTests
{
    [Fact]
    public void Subscription_rejects_non_positive_limits()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Throws<ArgumentOutOfRangeException>(() => new TenantSubscription(Guid.NewGuid(), Guid.NewGuid(),
            PlanCode.Starter, SubscriptionStatus.Trialing, 0, 1, 1, 1, now, now.AddMonths(1), now));
    }

    [Fact]
    public void Tenant_can_be_suspended_and_reactivated()
    {
        var tenant = new Tenant(Guid.NewGuid(), "Cafe", "cafe", DateTimeOffset.UtcNow);
        tenant.SetActive(false, DateTimeOffset.UtcNow);
        Assert.False(tenant.IsActive);
        tenant.SetActive(true, DateTimeOffset.UtcNow);
        Assert.True(tenant.IsActive);
    }
}
