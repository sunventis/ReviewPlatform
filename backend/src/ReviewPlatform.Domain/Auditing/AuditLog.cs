using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Auditing;

public sealed class AuditLog : Entity, ITenantScopedEntity
{
    private AuditLog() { }

    public AuditLog(Guid id, Guid tenantId, Guid? userId, string action, string entityType,
        string entityId, DateTimeOffset createdAtUtc, string? changesJson = null,
        string? correlationId = null, string? ipAddress = null)
    {
        Id = id;
        TenantId = tenantId;
        UserId = userId;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        CreatedAtUtc = createdAtUtc;
        ChangesJson = changesJson;
        CorrelationId = correlationId;
        IpAddress = ipAddress;
    }

    public Guid TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityType { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string? ChangesJson { get; private set; }
    public string? CorrelationId { get; private set; }
    public string? IpAddress { get; private set; }
}
