using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Domain.Tenants;

namespace ReviewPlatform.Application.Features.Platform;

public sealed record BootstrapAdminResponse(Guid Id, string Email, string DisplayName);
public sealed record BootstrapCreationResult(Guid? UserId,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => UserId.HasValue;
}

public interface IPlatformBootstrapGateway
{
    bool IsKeyValid(string suppliedKey);
    Task<bool> AdminExistsAsync(CancellationToken cancellationToken);
    Task<BootstrapCreationResult> CreateAdminAsync(string email, string displayName,
        string password, DateTimeOffset now, CancellationToken cancellationToken);
}

public sealed record PlatformTenantDto(Guid Id, string Name, string Slug, bool IsActive,
    DateTimeOffset CreatedAtUtc, PlanCode Plan, SubscriptionStatus Status,
    DateTimeOffset PeriodEndUtc);

public sealed record UsageValue(int Used, int Limit);
public sealed record FeedbackUsageValue(int Used, int Limit, int Overage);
public sealed record TenantUsageResponse(PlanCode Plan, SubscriptionStatus Status,
    DateTimeOffset PeriodStartUtc, DateTimeOffset PeriodEndUtc, UsageValue Users,
    UsageValue Locations, UsageValue Touchpoints, FeedbackUsageValue MonthlyFeedback);

public sealed record SupportDiagnosticsResponse(Guid TenantId, int PendingOutbox,
    int DeadLetterOutbox, DateTimeOffset? LastFeedbackUtc, DateTimeOffset? LastAuditUtc,
    string Note);

public interface IPlatformManagementRepository
{
    Task<IReadOnlyList<PlatformTenantDto>> ListTenantsAsync(CancellationToken cancellationToken);
    Task<Tenant?> FindTenantAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<TenantSubscription?> FindSubscriptionAsync(Guid tenantId, bool tracking,
        CancellationToken cancellationToken);
    Task<TenantUsageResponse?> GetUsageAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<SupportDiagnosticsResponse?> GetDiagnosticsAsync(Guid tenantId,
        CancellationToken cancellationToken);
    void AddAudit(Guid tenantId, Guid actorId, string action, Guid entityId, DateTimeOffset now);
}
