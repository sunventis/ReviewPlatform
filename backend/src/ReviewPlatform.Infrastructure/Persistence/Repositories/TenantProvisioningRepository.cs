using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Tenants.Create;
using ReviewPlatform.Domain.Memberships;
using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Domain.Tenants;
using ReviewPlatform.Infrastructure.Operations;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class TenantProvisioningRepository(ApplicationDbContext dbContext)
    : ITenantProvisioningRepository
{
    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        dbContext.Tenants.AnyAsync(x => x.Slug == slug, cancellationToken);

    public Task<TenantOwnerContext?> FindOwnerContextAsync(Guid tenantId,
        CancellationToken cancellationToken) =>
        (from tenant in dbContext.Tenants.AsNoTracking()
         join membership in dbContext.TenantMemberships.IgnoreQueryFilters().AsNoTracking()
             on tenant.Id equals membership.TenantId
         where tenant.Id == tenantId && membership.Role == ReviewPlatform.Domain.Authorization.TenantRole.TenantOwner
             && membership.IsActive
         orderby membership.CreatedAtUtc
         select new TenantOwnerContext(tenant.Id, tenant.Slug, membership.UserId))
        .FirstOrDefaultAsync(cancellationToken);

    public void AddTenant(Tenant tenant) => dbContext.Tenants.Add(tenant);
    public void AddSubscription(TenantSubscription subscription) =>
        dbContext.TenantSubscriptions.Add(subscription);
    public void AddMembership(TenantMembership membership) => dbContext.TenantMemberships.Add(membership);

    public void QueueOwnerOnboarding(Guid tenantId, string recipient, string onboardingUrl,
        DateTimeOffset now) => dbContext.OutboxMessages.Add(new OutboxMessage(Guid.NewGuid(), tenantId,
        "EmailNotification", JsonSerializer.Serialize(new OutboxWorker.EmailNotificationPayload(recipient,
            "NPlatform hesabınızı oluşturun",
            $"Şifrenizi belirlemek için bağlantıyı kullanın: {onboardingUrl}")), now));
}
