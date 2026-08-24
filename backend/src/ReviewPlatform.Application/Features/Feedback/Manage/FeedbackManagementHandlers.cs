using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Application.Features.Feedback.Manage;

public sealed class ListFeedbackQueryHandler(IFeedbackManagementRepository repository)
    : IRequestHandler<ListFeedbackQuery, Result<FeedbackListResponse>>
{
    public async Task<Result<FeedbackListResponse>> Handle(ListFeedbackQuery request,
        CancellationToken cancellationToken)
    {
        if (request.LocationId.HasValue && !await repository.CanUserAccessLocationAsync(request.ActorId,
                request.LocationId.Value, cancellationToken))
            return Result<FeedbackListResponse>.Failure(new Error("feedback.location_forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        return Result<FeedbackListResponse>.Success(await repository.ListAsync(request.ActorId,
            request.LocationId, request.Status, request.Rating, page, pageSize, cancellationToken));
    }
}

public sealed class GetFeedbackQueryHandler(IFeedbackManagementRepository repository)
    : IRequestHandler<GetFeedbackQuery, Result<FeedbackDetailsDto>>
{
    public async Task<Result<FeedbackDetailsDto>> Handle(GetFeedbackQuery request,
        CancellationToken cancellationToken)
    {
        var feedback = await repository.FindFeedbackAsync(request.FeedbackId, false, cancellationToken);
        if (feedback is null) return Result<FeedbackDetailsDto>.Failure(new Error("feedback.not_found",
            "Geri bildirim bulunamadı.", ErrorType.NotFound));
        if (!await repository.CanUserAccessLocationAsync(request.ActorId, feedback.LocationId,
                cancellationToken))
            return Result<FeedbackDetailsDto>.Failure(new Error("feedback.location_forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        var details = await repository.GetDetailsAsync(request.FeedbackId, cancellationToken);
        return details is null ? Result<FeedbackDetailsDto>.Failure(new Error("feedback.not_found",
            "Geri bildirim bulunamadı.", ErrorType.NotFound)) : Result<FeedbackDetailsDto>.Success(details);
    }
}

public sealed class ChangeFeedbackStatusCommandHandler(IFeedbackManagementRepository repository,
    IClock clock) : IRequestHandler<ChangeFeedbackStatusCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ChangeFeedbackStatusCommand request,
        CancellationToken cancellationToken)
    {
        var feedback = await repository.FindFeedbackAsync(request.FeedbackId, true, cancellationToken);
        if (feedback is null) return NotFound();
        if (!await repository.CanUserAccessLocationAsync(request.ActorId, feedback.LocationId,
                cancellationToken))
            return Result<bool>.Failure(new Error("feedback.location_forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        if (request.AssignedToUserId.HasValue && !await repository.CanUserAccessLocationAsync(
                request.AssignedToUserId.Value, feedback.LocationId, cancellationToken))
            return Result<bool>.Failure(new Error("feedback.assignee_invalid",
                "Atanan kullanıcının bu şubeye erişim yetkisi yok.", ErrorType.Validation));
        feedback.ChangeStatus(request.Status, request.AssignedToUserId, clock.UtcNow);
        return Result<bool>.Success(true);
    }

    private static Result<bool> NotFound() => Result<bool>.Failure(new Error("feedback.not_found",
        "Geri bildirim bulunamadı.", ErrorType.NotFound));
}

public sealed class AddFeedbackNoteCommandHandler(IFeedbackManagementRepository repository,
    ICurrentTenant tenant, IClock clock)
    : IRequestHandler<AddFeedbackNoteCommand, Result<FeedbackNoteResponse>>
{
    public async Task<Result<FeedbackNoteResponse>> Handle(AddFeedbackNoteCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue) return Result<FeedbackNoteResponse>.Failure(new Error("tenant.missing",
            "İşletme hesabı bilgisi bulunamadı.", ErrorType.Forbidden));
        var feedback = await repository.FindFeedbackAsync(request.FeedbackId, false, cancellationToken);
        if (feedback is null) return Result<FeedbackNoteResponse>.Failure(new Error("feedback.not_found",
            "Geri bildirim bulunamadı.", ErrorType.NotFound));
        if (!await repository.CanUserAccessLocationAsync(request.ActorId, feedback.LocationId,
                cancellationToken))
            return Result<FeedbackNoteResponse>.Failure(new Error("feedback.location_forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        var note = new FeedbackNote(Guid.NewGuid(), tenant.Id.Value, feedback.Id, request.ActorId,
            request.Text, clock.UtcNow);
        repository.AddNote(note);
        return Result<FeedbackNoteResponse>.Success(new(note.Id, note.Text, note.CreatedAtUtc));
    }
}

public sealed class GetFeedbackOverviewQueryHandler(IFeedbackManagementRepository repository)
    : IRequestHandler<GetFeedbackOverviewQuery, FeedbackOverviewResponse>
{
    public Task<FeedbackOverviewResponse> Handle(GetFeedbackOverviewQuery request,
        CancellationToken cancellationToken) => repository.OverviewAsync(request.ActorId, cancellationToken);
}
