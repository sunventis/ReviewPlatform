using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Feedback;

public sealed class FeedbackCategoryTag : ITenantScopedEntity
{
    private FeedbackCategoryTag() { }

    public FeedbackCategoryTag(Guid tenantId, Guid feedbackId, FeedbackCategory category)
    {
        TenantId = tenantId;
        FeedbackId = feedbackId;
        Category = category;
    }

    public Guid TenantId { get; private set; }
    public Guid FeedbackId { get; private set; }
    public FeedbackCategory Category { get; private set; }
}
