using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Application.Features.Feedback.Manage;

public sealed record ListFeedbackQuery(Guid ActorId, Guid? LocationId, FeedbackStatus? Status,
    int? Rating, int Page, int PageSize) : IQuery<Result<FeedbackListResponse>>;

public sealed record GetFeedbackQuery(Guid ActorId, Guid FeedbackId)
    : IQuery<Result<FeedbackDetailsDto>>;

public sealed record ChangeFeedbackStatusCommand(Guid ActorId, Guid FeedbackId,
    FeedbackStatus Status, Guid? AssignedToUserId) : ICommand<Result<bool>>, ITransactionalCommand;

public sealed record AddFeedbackNoteCommand(Guid ActorId, Guid FeedbackId, string Text)
    : ICommand<Result<FeedbackNoteResponse>>, ITransactionalCommand;

public sealed record GetFeedbackOverviewQuery(Guid ActorId)
    : IQuery<FeedbackOverviewResponse>;

public sealed class ListFeedbackValidator : IRequestValidator<ListFeedbackQuery>
{
    public IReadOnlyDictionary<string, string[]> Validate(ListFeedbackQuery request) =>
        request.Rating.HasValue && request.Rating is < 1 or > 5
            ? new Dictionary<string, string[]> { ["rating"] = ["Puan 1 ile 5 arasında olmalıdır."] }
            : new Dictionary<string, string[]>();
}

public sealed class ChangeFeedbackStatusValidator : IRequestValidator<ChangeFeedbackStatusCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(ChangeFeedbackStatusCommand request) =>
        Enum.IsDefined(request.Status) ? new Dictionary<string, string[]>()
            : new Dictionary<string, string[]> { ["status"] = ["Durum geçersizdir."] };
}

public sealed class AddFeedbackNoteValidator : IRequestValidator<AddFeedbackNoteCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(AddFeedbackNoteCommand request) =>
        string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 2000
            ? new Dictionary<string, string[]>
                { ["text"] = ["Not zorunludur ve en fazla 2000 karakter olabilir."] }
            : new Dictionary<string, string[]>();
}
