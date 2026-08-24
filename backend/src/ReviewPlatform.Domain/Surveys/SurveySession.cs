using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Surveys;

public sealed class SurveySession : Entity, ITenantScopedEntity
{
    private SurveySession() { }

    public SurveySession(Guid id, Guid tenantId, Guid qrCodeId, Guid locationId, Guid touchpointId,
        string accessTokenHash, string deviceIdentifierHash, string ipAddressHash,
        DateTimeOffset expiresAtUtc, DateTimeOffset createdAtUtc)
    {
        Id = id;
        TenantId = tenantId;
        QrCodeId = qrCodeId;
        LocationId = locationId;
        TouchpointId = touchpointId;
        AccessTokenHash = accessTokenHash;
        DeviceIdentifierHash = deviceIdentifierHash;
        IpAddressHash = ipAddressHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid QrCodeId { get; private set; }
    public Guid LocationId { get; private set; }
    public Guid TouchpointId { get; private set; }
    public string AccessTokenHash { get; private set; } = string.Empty;
    public string? DeviceIdentifierHash { get; private set; }
    public string? IpAddressHash { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public bool CanSubmit(DateTimeOffset now) => !CompletedAtUtc.HasValue && ExpiresAtUtc > now;

    public void Complete(DateTimeOffset now)
    {
        if (!CanSubmit(now)) throw new InvalidOperationException("Anket oturumunun süresi dolmuş veya oturum daha önce tamamlanmış.");
        CompletedAtUtc = now;
        UpdatedAtUtc = now;
    }

    public void ClearAbusePreventionSignals(DateTimeOffset now)
    {
        DeviceIdentifierHash = null;
        IpAddressHash = null;
        UpdatedAtUtc = now;
    }
}
