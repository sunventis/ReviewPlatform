using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Feedback.Submit;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Domain.Surveys;
using ReviewPlatform.Infrastructure.Operations;
using ReviewPlatform.Application.Features.PublicSurveys;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class SubmitFeedbackRepository(ApplicationDbContext dbContext)
    : ISubmitFeedbackRepository
{
    public Task<SurveySession?> FindSessionAsync(string accessTokenHash,
        CancellationToken cancellationToken) => dbContext.SurveySessions.IgnoreQueryFilters()
        .SingleOrDefaultAsync(x => x.AccessTokenHash == accessTokenHash, cancellationToken);

    public Task<bool> FeedbackExistsAsync(Guid sessionId, CancellationToken cancellationToken) =>
        dbContext.Feedback.AnyAsync(x => x.SessionId == sessionId, cancellationToken);

    public async Task<SubmissionLimitSnapshot> GetSubmissionLimitsAsync(Guid locationId,
        Guid touchpointId, string deviceIdentifierHash, string ipAddressHash, DateTimeOffset now,
        Guid? excludedSessionId, CancellationToken cancellationToken)
    {
        var completed = dbContext.SurveySessions.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompletedAtUtc != null &&
                (!excludedSessionId.HasValue || x.Id != excludedSessionId.Value));
        var dayThreshold = now.AddHours(-24);
        var deviceTouchpointCount = await completed.CountAsync(x =>
            x.TouchpointId == touchpointId && x.DeviceIdentifierHash == deviceIdentifierHash &&
            x.CompletedAtUtc >= dayThreshold, cancellationToken);
        var deviceLocationCount = await completed.CountAsync(x =>
            x.LocationId == locationId && x.DeviceIdentifierHash == deviceIdentifierHash &&
            x.CompletedAtUtc >= dayThreshold, cancellationToken);
        var hourThreshold = now.AddHours(-1);
        var ipLocationCount = await completed.CountAsync(x =>
            x.LocationId == locationId && x.IpAddressHash == ipAddressHash &&
            x.CompletedAtUtc >= hourThreshold, cancellationToken);
        return new(deviceTouchpointCount, deviceLocationCount, ipLocationCount);
    }

    public void AddFeedback(CustomerFeedback feedback) => dbContext.Feedback.Add(feedback);

    public void AddCategory(FeedbackCategoryTag category) => dbContext.FeedbackCategoryTags.Add(category);

    public void QueueSubmittedNotification(Guid tenantId, Guid feedbackId, DateTimeOffset now) =>
        dbContext.OutboxMessages.Add(new OutboxMessage(Guid.NewGuid(), tenantId, "FeedbackSubmitted",
            JsonSerializer.Serialize(new OutboxWorker.FeedbackSubmittedPayload(feedbackId)), now));

    public Task<FeedbackRouting?> GetRoutingAsync(Guid locationId,
        CancellationToken cancellationToken) => dbContext.Locations.AsNoTracking()
        .Where(x => x.Id == locationId)
        .Select(x => new FeedbackRouting(x.GooglePlaceId, x.WhatsappNumber))
        .SingleOrDefaultAsync(cancellationToken);
}
