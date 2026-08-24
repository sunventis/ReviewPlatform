using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Feedback;

public sealed class ReviewLinkClick : Entity, ITenantScopedEntity
{
    private ReviewLinkClick() { }

    public ReviewLinkClick(Guid id, Guid tenantId, Guid sessionId, Guid locationId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        TenantId = tenantId;
        SessionId = sessionId;
        LocationId = locationId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid LocationId { get; private set; }
}
