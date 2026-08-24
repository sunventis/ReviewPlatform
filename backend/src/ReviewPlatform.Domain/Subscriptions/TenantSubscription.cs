using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Subscriptions;

public enum SubscriptionStatus { Trialing = 1, Active = 2, PastDue = 3, Canceled = 4 }
public enum PlanCode { Starter = 1, Growth = 2, Scale = 3 }

public sealed class TenantSubscription : Entity
{
    private TenantSubscription() { }

    public TenantSubscription(Guid id, Guid tenantId, PlanCode plan, SubscriptionStatus status,
        int maxUsers, int maxLocations, int maxTouchpoints, int monthlyFeedbackLimit,
        DateTimeOffset periodStartUtc, DateTimeOffset periodEndUtc, DateTimeOffset createdAtUtc)
    {
        Id = id; TenantId = tenantId; CreatedAtUtc = createdAtUtc;
        Change(plan, status, maxUsers, maxLocations, maxTouchpoints, monthlyFeedbackLimit,
            periodStartUtc, periodEndUtc, createdAtUtc);
    }

    public Guid TenantId { get; private set; }
    public PlanCode Plan { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public int MaxUsers { get; private set; }
    public int MaxLocations { get; private set; }
    public int MaxTouchpoints { get; private set; }
    public int MonthlyFeedbackLimit { get; private set; }
    public DateTimeOffset PeriodStartUtc { get; private set; }
    public DateTimeOffset PeriodEndUtc { get; private set; }

    public void Change(PlanCode plan, SubscriptionStatus status, int maxUsers, int maxLocations,
        int maxTouchpoints, int monthlyFeedbackLimit, DateTimeOffset periodStartUtc,
        DateTimeOffset periodEndUtc, DateTimeOffset now)
    {
        if (maxUsers < 1 || maxLocations < 1 || maxTouchpoints < 1 || monthlyFeedbackLimit < 1)
            throw new ArgumentOutOfRangeException(nameof(maxUsers), "Paket limitleri sıfırdan büyük olmalıdır.");
        if (periodEndUtc <= periodStartUtc) throw new ArgumentException("Abonelik dönemi geçersizdir.");
        Plan = plan; Status = status; MaxUsers = maxUsers; MaxLocations = maxLocations;
        MaxTouchpoints = maxTouchpoints; MonthlyFeedbackLimit = monthlyFeedbackLimit;
        PeriodStartUtc = periodStartUtc; PeriodEndUtc = periodEndUtc; UpdatedAtUtc = now;
    }
}
