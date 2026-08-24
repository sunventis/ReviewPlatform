using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Surveys;

public sealed class Touchpoint : Entity, ITenantScopedEntity
{
    private Touchpoint() { }

    public Touchpoint(Guid id, Guid tenantId, Guid locationId, string name, string code,
        TouchpointType type, DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty || locationId == Guid.Empty)
            throw new ArgumentException("Geçerli kimlik bilgileri zorunludur.");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Masa adı ve masa kodu zorunludur.");
        Id = id;
        TenantId = tenantId;
        LocationId = locationId;
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Type = type;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid LocationId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Code { get; private set; } = string.Empty;
    public TouchpointType Type { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string code, TouchpointType type, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Masa adı ve masa kodu zorunludur.");
        Name = name.Trim();
        Code = code.Trim().ToUpperInvariant();
        Type = type;
        UpdatedAtUtc = now;
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        UpdatedAtUtc = now;
    }
}
