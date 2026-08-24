using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.QrCodes.Create;

public sealed class CreateQrCodeCommandHandler(ICreateQrCodeRepository repository,
    ICurrentTenant tenant, IClock clock, ISecureTokenService tokens,
    IPublicAppLinkBuilder links)
    : IRequestHandler<CreateQrCodeCommand, Result<CreateQrCodeResponse>>
{
    public async Task<Result<CreateQrCodeResponse>> Handle(CreateQrCodeCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue)
            return Result<CreateQrCodeResponse>.Failure(new Error(
                "tenant.missing", "İşletme hesabı bilgisi zorunludur.", ErrorType.Forbidden));

        var now = clock.UtcNow;
        if (request.ExpiresAtUtc.HasValue && request.ExpiresAtUtc <= now)
            return Result<CreateQrCodeResponse>.Failure(new Error(
                "qr.expiration_invalid", "Son kullanma tarihi gelecekte olmalıdır.", ErrorType.Validation,
                new Dictionary<string, string[]> { ["expiresAtUtc"] = ["Son kullanma tarihi gelecekte olmalıdır."] }));

        var touchpoint = await repository.FindActiveTouchpointAsync(request.TouchpointId, cancellationToken);
        if (touchpoint is null)
            return Result<CreateQrCodeResponse>.Failure(new Error(
                "touchpoint.not_found", "Aktif masa bulunamadı.", ErrorType.NotFound));
        if (!await repository.CanCurrentUserAccessLocationAsync(touchpoint.LocationId, cancellationToken))
            return Result<CreateQrCodeResponse>.Failure(new Error(
                "location.forbidden", "Bu şubeye erişim yetkiniz yok.", ErrorType.Forbidden));

        await repository.RevokeActiveAsync(touchpoint.Id, now, cancellationToken);
        var rawToken = tokens.Generate();
        var qrCode = new SurveyQrCode(Guid.NewGuid(), tenant.Id.Value, touchpoint.Id,
            tokens.Hash(rawToken), rawToken[..10], now, request.ExpiresAtUtc);
        repository.Add(qrCode);

        return Result<CreateQrCodeResponse>.Success(new CreateQrCodeResponse(qrCode.Id,
            qrCode.TouchpointId, qrCode.TokenPrefix, qrCode.ExpiresAtUtc, links.Survey(rawToken)));
    }
}
