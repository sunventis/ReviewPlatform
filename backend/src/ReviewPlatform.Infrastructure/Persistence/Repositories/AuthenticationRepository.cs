using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Authentication;
using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Infrastructure.Operations;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class AuthenticationRepository(ApplicationDbContext dbContext)
    : IAuthenticationRepository
{
    public Task<AuthenticationTenant?> FindTenantAsync(string slug, CancellationToken cancellationToken) =>
        (from tenant in dbContext.Tenants.AsNoTracking()
         join subscription in dbContext.TenantSubscriptions.AsNoTracking()
             on tenant.Id equals subscription.TenantId
         where tenant.Slug == slug && tenant.IsActive
         select new AuthenticationTenant(tenant.Id, tenant.Name, tenant.Slug,
             subscription.Status != SubscriptionStatus.Canceled))
        .SingleOrDefaultAsync(cancellationToken);

    public Task<AuthenticationMembership?> FindMembershipAsync(Guid tenantId, Guid userId,
        CancellationToken cancellationToken) => dbContext.TenantMemberships.IgnoreQueryFilters()
        .AsNoTracking().Where(x => x.TenantId == tenantId && x.UserId == userId && x.IsActive)
        .Select(x => new AuthenticationMembership(x.Role)).SingleOrDefaultAsync(cancellationToken);

    public void QueueEmail(Guid tenantId, string recipient, string subject, string body,
        DateTimeOffset now) => dbContext.OutboxMessages.Add(new OutboxMessage(Guid.NewGuid(), tenantId,
        "EmailNotification", JsonSerializer.Serialize(
            new OutboxWorker.EmailNotificationPayload(recipient, subject, body)), now));
}
