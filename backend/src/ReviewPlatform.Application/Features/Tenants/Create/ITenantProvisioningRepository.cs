using ReviewPlatform.Domain.Memberships;
using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Domain.Tenants;

namespace ReviewPlatform.Application.Features.Tenants.Create;

public interface ITenantProvisioningRepository
{
    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);
    Task<TenantOwnerContext?> FindOwnerContextAsync(Guid tenantId, CancellationToken cancellationToken);
    void AddTenant(Tenant tenant);
    void AddSubscription(TenantSubscription subscription);
    void AddMembership(TenantMembership membership);
    void QueueOwnerOnboarding(Guid tenantId, string recipient, string onboardingUrl,
        DateTimeOffset now);
}

public sealed record TenantOwnerContext(Guid TenantId, string TenantSlug, Guid UserId);
