using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Memberships;

public sealed class TenantMembership : Entity, ITenantScopedEntity
{
    private TenantMembership() { }

    public TenantMembership(Guid id, Guid tenantId, Guid userId, TenantRole role,
        bool allLocations, DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty || userId == Guid.Empty)
            throw new ArgumentException("Geçerli kimlik bilgileri zorunludur.");
        Id = id;
        TenantId = tenantId;
        UserId = userId;
        Role = role;
        AllLocations = allLocations;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public TenantRole Role { get; private set; }
    public bool AllLocations { get; private set; }
    public bool IsActive { get; private set; }

    public void ChangeRole(TenantRole role, bool allLocations, DateTimeOffset now)
    {
        Role = role;
        AllLocations = allLocations;
        UpdatedAtUtc = now;
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        UpdatedAtUtc = now;
    }
}
