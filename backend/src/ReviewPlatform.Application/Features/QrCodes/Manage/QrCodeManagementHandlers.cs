using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Features.Touchpoints;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.QrCodes.Manage;

public sealed class ListQrCodesQueryHandler(IQrCodeManagementRepository repository,
    ITouchpointRepository touchpoints)
    : IRequestHandler<ListQrCodesQuery, Result<IReadOnlyList<QrCodeDto>>>
{
    public async Task<Result<IReadOnlyList<QrCodeDto>>> Handle(ListQrCodesQuery request,
        CancellationToken cancellationToken)
    {
        if (request.TouchpointId.HasValue)
        {
            var locationId = await repository.FindTouchpointLocationAsync(request.TouchpointId.Value,
                cancellationToken);
            if (!locationId.HasValue)
                return Result<IReadOnlyList<QrCodeDto>>.Failure(new Error("touchpoint.not_found",
                    "Masa bulunamadı.", ErrorType.NotFound));
            if (!await touchpoints.CurrentUserCanAccessAsync(locationId.Value, cancellationToken))
                return Result<IReadOnlyList<QrCodeDto>>.Failure(new Error("location.forbidden",
                    "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        }
        return Result<IReadOnlyList<QrCodeDto>>.Success(
            await repository.ListForCurrentUserAsync(request.TouchpointId, cancellationToken));
    }
}

public sealed class RevokeQrCodeCommandHandler(IQrCodeManagementRepository repository,
    ITouchpointRepository touchpoints, IClock clock)
    : IRequestHandler<RevokeQrCodeCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RevokeQrCodeCommand request,
        CancellationToken cancellationToken)
    {
        var context = await repository.FindWithLocationAsync(request.Id, cancellationToken);
        if (context is null) return Result<bool>.Failure(new Error("qr.not_found",
            "QR kod bulunamadı.", ErrorType.NotFound));
        if (!await touchpoints.CurrentUserCanAccessAsync(context.Value.LocationId, cancellationToken))
            return Result<bool>.Failure(new Error("location.forbidden",
                "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));
        if (context.Value.QrCode.IsActive) context.Value.QrCode.Revoke(clock.UtcNow);
        return Result<bool>.Success(true);
    }
}
