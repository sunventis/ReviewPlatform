using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Platform;
using ReviewPlatform.Domain.Auditing;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Domain.Tenants;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class PlatformManagementRepository(ApplicationDbContext dbContext)
    : IPlatformManagementRepository
{
    public async Task<IReadOnlyList<PlatformTenantDto>> ListTenantsAsync(
        CancellationToken cancellationToken) => await (from tenant in dbContext.Tenants.AsNoTracking()
        join subscription in dbContext.TenantSubscriptions.AsNoTracking()
            on tenant.Id equals subscription.TenantId
        orderby tenant.Name
        select new PlatformTenantDto(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive,
            tenant.CreatedAtUtc, subscription.Plan, subscription.Status,
            subscription.PeriodEndUtc)).ToListAsync(cancellationToken);

    public Task<Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken) =>
        dbContext.Tenants.SingleOrDefaultAsync(x => x.Id == tenantId, cancellationToken);

    public Task<TenantSubscription?> FindSubscriptionAsync(Guid tenantId, bool tracking,
        CancellationToken cancellationToken)
    {
        var query = dbContext.TenantSubscriptions.AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.TenantId == tenantId, cancellationToken);
    }

    public async Task<TenantUsageResponse?> GetUsageAsync(Guid tenantId,
        CancellationToken cancellationToken)
    {
        var subscription = await FindSubscriptionAsync(tenantId, false, cancellationToken);
        if (subscription is null) return null;
        var users = await dbContext.TenantMemberships.IgnoreQueryFilters()
            .CountAsync(x => x.TenantId == tenantId && x.IsActive, cancellationToken);
        var locations = await dbContext.Locations.IgnoreQueryFilters()
            .CountAsync(x => x.TenantId == tenantId && x.IsActive, cancellationToken);
        var touchpoints = await dbContext.Touchpoints.IgnoreQueryFilters()
            .CountAsync(x => x.TenantId == tenantId && x.IsActive, cancellationToken);
        var feedback = await dbContext.Feedback.IgnoreQueryFilters().CountAsync(x =>
            x.TenantId == tenantId && x.CreatedAtUtc >= subscription.PeriodStartUtc &&
            x.CreatedAtUtc < subscription.PeriodEndUtc, cancellationToken);
        return new(subscription.Plan, subscription.Status, subscription.PeriodStartUtc,
            subscription.PeriodEndUtc, new(users, subscription.MaxUsers),
            new(locations, subscription.MaxLocations), new(touchpoints, subscription.MaxTouchpoints),
            new(feedback, subscription.MonthlyFeedbackLimit,
                Math.Max(0, feedback - subscription.MonthlyFeedbackLimit)));
    }

    public async Task<SupportDiagnosticsResponse?> GetDiagnosticsAsync(Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Tenants.AnyAsync(x => x.Id == tenantId, cancellationToken)) return null;
        var pending = await dbContext.OutboxMessages.IgnoreQueryFilters().CountAsync(x =>
            x.TenantId == tenantId && x.ProcessedAtUtc == null && x.DeadLetteredAtUtc == null,
            cancellationToken);
        var deadLetters = await dbContext.OutboxMessages.IgnoreQueryFilters().CountAsync(x =>
            x.TenantId == tenantId && x.DeadLetteredAtUtc != null, cancellationToken);
        var lastFeedbackUtc = await dbContext.Feedback.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).MaxAsync(x => (DateTimeOffset?)x.CreatedAtUtc,
                cancellationToken);
        var lastAuditUtc = await dbContext.AuditLogs.IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId).MaxAsync(x => (DateTimeOffset?)x.CreatedAtUtc,
                cancellationToken);
        return new(tenantId, pending, deadLetters, lastFeedbackUtc, lastAuditUtc,
            "Diagnostics intentionally excludes customer content and credentials. No impersonation is performed.");
    }

    public void AddAudit(Guid tenantId, Guid actorId, string action, Guid entityId,
        DateTimeOffset now) => dbContext.AuditLogs.Add(new AuditLog(Guid.NewGuid(), tenantId,
        actorId, action, "PlatformTenant", entityId.ToString(), now));
}
