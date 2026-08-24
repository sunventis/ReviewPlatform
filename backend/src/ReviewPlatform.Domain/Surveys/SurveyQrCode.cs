using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Surveys;

public sealed class SurveyQrCode : Entity, ITenantScopedEntity
{
    private SurveyQrCode() { }

    public SurveyQrCode(Guid id, Guid tenantId, Guid touchpointId, string tokenHash,
        string tokenPrefix, DateTimeOffset createdAtUtc, DateTimeOffset? expiresAtUtc = null)
    {
        Id = id;
        TenantId = tenantId;
        TouchpointId = touchpointId;
        TokenHash = tokenHash;
        TokenPrefix = tokenPrefix;
        ExpiresAtUtc = expiresAtUtc;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid TouchpointId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public string TokenPrefix { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool CanBeUsed(DateTimeOffset now) => IsActive && (!ExpiresAtUtc.HasValue || ExpiresAtUtc > now);

    public void Revoke(DateTimeOffset now)
    {
        IsActive = false;
        RevokedAtUtc = now;
        UpdatedAtUtc = now;
    }
}
