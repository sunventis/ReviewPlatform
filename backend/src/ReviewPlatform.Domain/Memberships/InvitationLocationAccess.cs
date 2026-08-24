using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Memberships;

public sealed class InvitationLocationAccess : ITenantScopedEntity
{
    private InvitationLocationAccess() { }

    public InvitationLocationAccess(Guid tenantId, Guid invitationId, Guid locationId)
    {
        TenantId = tenantId;
        InvitationId = invitationId;
        LocationId = locationId;
    }

    public Guid TenantId { get; private set; }
    public Guid InvitationId { get; private set; }
    public Guid LocationId { get; private set; }
}
