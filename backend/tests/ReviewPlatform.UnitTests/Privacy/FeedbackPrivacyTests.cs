using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.UnitTests.Privacy;

public sealed class FeedbackPrivacyTests
{
    [Fact]
    public void Anonymize_removes_personal_and_free_text_data_but_keeps_rating()
    {
        var feedback = new CustomerFeedback(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), 2, "Complaint", "person@example.com", "+905551112233", true,
            DateTimeOffset.UtcNow, "2026-08-22");
        feedback.Anonymize(DateTimeOffset.UtcNow.AddDays(1));
        Assert.Equal(2, feedback.Rating);
        Assert.Null(feedback.Message);
        Assert.Null(feedback.ContactEmail);
        Assert.Null(feedback.ContactPhone);
        Assert.False(feedback.ContactConsent);
        Assert.NotNull(feedback.AnonymizedAtUtc);
    }
}
