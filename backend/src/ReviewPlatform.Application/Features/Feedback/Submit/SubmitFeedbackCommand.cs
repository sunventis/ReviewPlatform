using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Application.Features.Feedback.Submit;

public sealed record SubmitFeedbackCommand(string SessionToken, int Rating, string? Message,
    IReadOnlyCollection<FeedbackCategory>? Categories, string? ContactEmail, string? ContactPhone,
    bool ContactConsent, string? ConsentTextVersion)
    : ICommand<Result<SubmitFeedbackResponse>>, ITransactionalCommand;

public sealed record SubmitFeedbackResponse(Guid Id, FeedbackStatus Status,
    string? GoogleReviewUrl, string? PrivateContactUrl);
