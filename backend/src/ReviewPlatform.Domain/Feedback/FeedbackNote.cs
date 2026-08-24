using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Feedback;

public sealed class FeedbackNote : Entity, ITenantScopedEntity
{
    private FeedbackNote() { }

    public FeedbackNote(Guid id, Guid tenantId, Guid feedbackId, Guid userId, string text, DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > 2000)
            throw new ArgumentException("Not zorunludur ve en fazla 2000 karakter olabilir.");
        Id = id;
        TenantId = tenantId;
        FeedbackId = feedbackId;
        UserId = userId;
        Text = text.Trim();
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid FeedbackId { get; private set; }
    public Guid UserId { get; private set; }
    public string Text { get; private set; } = string.Empty;
}
