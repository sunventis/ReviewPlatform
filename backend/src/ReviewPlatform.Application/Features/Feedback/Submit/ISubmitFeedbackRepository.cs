using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;
using ReviewPlatform.Application.Features.PublicSurveys;

namespace ReviewPlatform.Application.Features.Feedback.Submit;

public interface ISubmitFeedbackRepository
{
    Task<SurveySession?> FindSessionAsync(string accessTokenHash, CancellationToken cancellationToken);
    Task<bool> FeedbackExistsAsync(Guid sessionId, CancellationToken cancellationToken);
    Task<SubmissionLimitSnapshot> GetSubmissionLimitsAsync(Guid locationId, Guid touchpointId,
        string deviceIdentifierHash, string ipAddressHash, DateTimeOffset now,
        Guid? excludedSessionId, CancellationToken cancellationToken);
    void AddFeedback(CustomerFeedback feedback);
    void AddCategory(FeedbackCategoryTag category);
    void QueueSubmittedNotification(Guid tenantId, Guid feedbackId, DateTimeOffset now);
    Task<FeedbackRouting?> GetRoutingAsync(Guid locationId, CancellationToken cancellationToken);
}

public sealed record FeedbackRouting(string? GooglePlaceId, string? WhatsappNumber);
