using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Feedback;

public sealed class CustomerFeedback : Entity, ITenantScopedEntity
{
    private CustomerFeedback() { }

    public CustomerFeedback(Guid id, Guid tenantId, Guid sessionId, Guid locationId, Guid touchpointId,
        int rating, string? message, string? contactEmail, string? contactPhone, bool contactConsent,
        DateTimeOffset createdAtUtc, string consentTextVersion = "2026-08-22")
    {
        if (rating is < 1 or > 5) throw new ArgumentOutOfRangeException(nameof(rating), "Puan 1 ile 5 arasında olmalıdır.");
        if (message?.Length > 1000) throw new ArgumentException("Yorum en fazla 1000 karakter olabilir.");
        if (!contactConsent && (!string.IsNullOrWhiteSpace(contactEmail) || !string.IsNullOrWhiteSpace(contactPhone)))
            throw new ArgumentException("İletişim bilgileri verildiğinde iletişim izni zorunludur.");

        Id = id;
        TenantId = tenantId;
        SessionId = sessionId;
        LocationId = locationId;
        TouchpointId = touchpointId;
        Rating = rating;
        Message = NormalizeOptional(message);
        ContactEmail = NormalizeOptional(contactEmail)?.ToLowerInvariant();
        ContactPhone = NormalizeOptional(contactPhone);
        ContactConsent = contactConsent;
        ConsentTextVersion = contactConsent ? consentTextVersion : null;
        Status = FeedbackStatus.New;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid LocationId { get; private set; }
    public Guid TouchpointId { get; private set; }
    public int Rating { get; private set; }
    public string? Message { get; private set; }
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }
    public bool ContactConsent { get; private set; }
    public string? ConsentTextVersion { get; private set; }
    public DateTimeOffset? AnonymizedAtUtc { get; private set; }
    public FeedbackStatus Status { get; private set; }
    public Guid? AssignedToUserId { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public void ChangeStatus(FeedbackStatus status, Guid? assignedToUserId, DateTimeOffset now)
    {
        Status = status;
        AssignedToUserId = assignedToUserId;
        ResolvedAtUtc = status == FeedbackStatus.Resolved ? now : null;
        UpdatedAtUtc = now;
    }

    public void Anonymize(DateTimeOffset now)
    {
        Message = null;
        ContactEmail = null;
        ContactPhone = null;
        ContactConsent = false;
        AssignedToUserId = null;
        AnonymizedAtUtc = now;
        UpdatedAtUtc = now;
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
