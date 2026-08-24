using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Privacy;

public sealed class AnonymizeFeedbackCommandHandler(IPrivacyRepository repository, IClock clock)
    : IRequestHandler<AnonymizeFeedbackCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(AnonymizeFeedbackCommand request,
        CancellationToken cancellationToken)
    {
        var feedback = await repository.FindFeedbackAsync(request.FeedbackId, cancellationToken);
        if (feedback is null) return Result<bool>.Failure(new Error("privacy.feedback_not_found",
            "Geri bildirim bulunamadı.", ErrorType.NotFound));
        if (!await repository.CanUserAccessLocationAsync(request.ActorId, feedback.LocationId,
                cancellationToken))
            return Result<bool>.Failure(new Error("privacy.location_forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        feedback.Anonymize(clock.UtcNow);
        return Result<bool>.Success(true);
    }
}

public sealed class ExportTenantDataCommandHandler(IPrivacyRepository repository,
    ICurrentTenant tenant, IClock clock)
    : IRequestHandler<ExportTenantDataCommand, Result<TenantExportResponse>>
{
    private const int SafetyLimit = 100_000;

    public async Task<Result<TenantExportResponse>> Handle(ExportTenantDataCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue) return Result<TenantExportResponse>.Failure(new Error(
            "tenant.missing", "İşletme hesabı bilgisi bulunamadı.", ErrorType.Forbidden));
        if (await repository.CountFeedbackAsync(cancellationToken) > SafetyLimit)
            return Result<TenantExportResponse>.Failure(new Error("privacy.export_too_large",
                "Veri dışa aktarımı anlık teslim için çok büyük. Platform desteğinden zamanlanmış dışa aktarım talep edin.",
                ErrorType.Conflict));
        var data = await repository.GetTenantExportAsync(cancellationToken);
        var now = clock.UtcNow;
        repository.AddExportAudit(tenant.Id.Value, request.ActorId, now);
        return Result<TenantExportResponse>.Success(new(now, "1.0", "Tenant business data",
            data.Businesses, data.Locations, data.Touchpoints, data.Users, data.Feedback));
    }
}
