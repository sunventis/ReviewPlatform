using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Application.Features.Feedback.Manage;

public sealed record FeedbackListItemDto(Guid Id, int Rating, string? Message, FeedbackStatus Status,
    DateTimeOffset CreatedAtUtc, DateTimeOffset? ResolvedAtUtc, Guid LocationId, string LocationName,
    Guid TouchpointId, string TouchpointName);

public sealed record FeedbackListResponse(int Page, int PageSize, int Total,
    IReadOnlyList<FeedbackListItemDto> Items);

public sealed record FeedbackNoteDto(Guid Id, string Text, DateTimeOffset CreatedAtUtc,
    Guid UserId, string DisplayName);

public sealed record FeedbackDetailsDto(Guid Id, Guid LocationId, Guid TouchpointId, int Rating,
    string? Message, string? ContactEmail, string? ContactPhone, bool ContactConsent,
    FeedbackStatus Status, Guid? AssignedToUserId, DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc, DateTimeOffset? ResolvedAtUtc,
    IReadOnlyList<FeedbackCategory> Categories, IReadOnlyList<FeedbackNoteDto> Notes);

public sealed record FeedbackNoteResponse(Guid Id, string Text, DateTimeOffset CreatedAtUtc);

public sealed record FeedbackOverviewResponse(int Total, double AverageRating, int Open,
    int Resolved, int GoogleReviewLinkClicks);

public interface IFeedbackManagementRepository
{
    Task<FeedbackListResponse> ListAsync(Guid actorId, Guid? locationId, FeedbackStatus? status,
        int? rating, int page, int pageSize, CancellationToken cancellationToken);
    Task<FeedbackDetailsDto?> GetDetailsAsync(Guid feedbackId, CancellationToken cancellationToken);
    Task<CustomerFeedback?> FindFeedbackAsync(Guid feedbackId, bool tracking,
        CancellationToken cancellationToken);
    Task<bool> CanUserAccessLocationAsync(Guid userId, Guid locationId,
        CancellationToken cancellationToken);
    void AddNote(FeedbackNote note);
    Task<FeedbackOverviewResponse> OverviewAsync(Guid actorId, CancellationToken cancellationToken);
}
