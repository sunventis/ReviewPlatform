using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Memberships;

public sealed class UserLocationAccess : ITenantScopedEntity
{
    private UserLocationAccess() { }

    public UserLocationAccess(Guid tenantId, Guid membershipId, Guid locationId)
    {
        TenantId = tenantId;
        MembershipId = membershipId;
        LocationId = locationId;
    }

    public Guid TenantId { get; private set; }
    public Guid MembershipId { get; private set; }
    public Guid LocationId { get; private set; }
}
