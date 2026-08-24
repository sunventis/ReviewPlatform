using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Operations;

public sealed class OutboxMessage : Entity, ITenantScopedEntity
{
    private OutboxMessage() { }

    public OutboxMessage(Guid id, Guid tenantId, string type, string payload, DateTimeOffset createdAtUtc)
    {
        Id = id;
        TenantId = tenantId;
        Type = type;
        Payload = payload;
        CreatedAtUtc = createdAtUtc;
        NextAttemptAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public int AttemptCount { get; private set; }
    public DateTimeOffset NextAttemptAtUtc { get; private set; }
    public DateTimeOffset? ProcessedAtUtc { get; private set; }
    public DateTimeOffset? DeadLetteredAtUtc { get; private set; }
    public string? LastError { get; private set; }
    public string? LockId { get; private set; }
    public DateTimeOffset? LockedUntilUtc { get; private set; }

    public void Lock(string lockId, DateTimeOffset untilUtc)
    {
        LockId = lockId;
        LockedUntilUtc = untilUtc;
    }

    public void Complete(DateTimeOffset now)
    {
        ProcessedAtUtc = now;
        LastError = null;
        LockId = null;
        LockedUntilUtc = null;
    }

    public void Fail(string error, DateTimeOffset now, int maxAttempts, TimeSpan retryDelay)
    {
        AttemptCount++;
        LastError = error.Length > 2000 ? error[..2000] : error;
        LockId = null;
        LockedUntilUtc = null;
        if (AttemptCount >= maxAttempts) DeadLetteredAtUtc = now;
        else NextAttemptAtUtc = now.Add(retryDelay);
    }
}
