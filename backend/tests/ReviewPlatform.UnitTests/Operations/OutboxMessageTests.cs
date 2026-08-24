using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Domain.Memberships;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.UnitTests.Operations;

public sealed class OutboxMessageTests
{
    [Fact]
    public void Failure_uses_retry_schedule_before_dead_lettering()
    {
        var now = DateTimeOffset.UtcNow;
        var message = new OutboxMessage(Guid.NewGuid(), Guid.NewGuid(), "FeedbackSubmitted", "{}", now);

        message.Fail("temporary", now, 2, TimeSpan.FromMinutes(1));
        Assert.Equal(1, message.AttemptCount);
        Assert.Equal(now.AddMinutes(1), message.NextAttemptAtUtc);
        Assert.Null(message.DeadLetteredAtUtc);

        message.Fail("permanent", now.AddMinutes(1), 2, TimeSpan.FromMinutes(2));
        Assert.Equal(2, message.AttemptCount);
        Assert.NotNull(message.DeadLetteredAtUtc);
    }

    [Fact]
    public void Complete_clears_lock_and_marks_processed()
    {
        var now = DateTimeOffset.UtcNow;
        var message = new OutboxMessage(Guid.NewGuid(), Guid.NewGuid(), "FeedbackSubmitted", "{}", now);
        message.Lock("worker", now.AddMinutes(1));

        message.Complete(now.AddSeconds(2));

        Assert.Equal(now.AddSeconds(2), message.ProcessedAtUtc);
        Assert.Null(message.LockId);
        Assert.Null(message.LockedUntilUtc);
    }

    [Fact]
    public void Membership_can_be_deactivated_and_reactivated()
    {
        var membership = new TenantMembership(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            TenantRole.Staff, true, DateTimeOffset.UtcNow);
        membership.SetActive(false, DateTimeOffset.UtcNow);
        Assert.False(membership.IsActive);
        membership.SetActive(true, DateTimeOffset.UtcNow);
        Assert.True(membership.IsActive);
    }
}
