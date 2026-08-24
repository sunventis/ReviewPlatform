using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;
using ReviewPlatform.Application.Features.PublicSurveys;

namespace ReviewPlatform.UnitTests.Surveys;

public sealed class SurveyAndFeedbackTests
{
    [Fact]
    public void QrCode_CannotBeUsedAfterRevocation()
    {
        var now = DateTimeOffset.Parse("2026-08-22T10:00:00Z");
        var qr = new SurveyQrCode(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new string('A', 64), "ABC123", now);

        Assert.True(qr.CanBeUsed(now));
        qr.Revoke(now.AddMinutes(1));

        Assert.False(qr.CanBeUsed(now.AddMinutes(2)));
        Assert.NotNull(qr.RevokedAtUtc);
    }

    [Fact]
    public void SurveySession_AllowsOnlyOneCompletion()
    {
        var now = DateTimeOffset.Parse("2026-08-22T10:00:00Z");
        var session = new SurveySession(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), new string('B', 64), new string('C', 64), new string('D', 64),
            now.AddMinutes(30), now);

        session.Complete(now.AddMinutes(1));

        Assert.False(session.CanSubmit(now.AddMinutes(2)));
        Assert.Throws<InvalidOperationException>(() => session.Complete(now.AddMinutes(2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Feedback_RejectsRatingOutsideScale(int rating)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CustomerFeedback(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            rating, null, null, null, false, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Feedback_RequiresConsentForContactDetails()
    {
        Assert.Throws<ArgumentException>(() => new CustomerFeedback(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            2, "Service was slow", "customer@example.com", null, false, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void SubmissionLimitPolicy_BlocksRepeatedRatingFromSameDeviceAndTable()
    {
        var error = SubmissionLimitPolicy.GetError(new SubmissionLimitSnapshot(1, 1, 1));

        Assert.NotNull(error);
        Assert.Equal("survey.device_touchpoint_limit", error.Code);
    }

    [Fact]
    public void SubmissionLimitPolicy_AllowsSubmissionBelowEveryLimit()
    {
        var error = SubmissionLimitPolicy.GetError(new SubmissionLimitSnapshot(0, 1, 4));

        Assert.Null(error);
    }
}
