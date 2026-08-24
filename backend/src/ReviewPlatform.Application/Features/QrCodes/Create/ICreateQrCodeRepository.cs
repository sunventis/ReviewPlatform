using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.QrCodes.Create;

public interface ICreateQrCodeRepository
{
    Task<QrTouchpoint?> FindActiveTouchpointAsync(Guid touchpointId,
        CancellationToken cancellationToken);
    Task<bool> CanCurrentUserAccessLocationAsync(Guid locationId,
        CancellationToken cancellationToken);
    Task RevokeActiveAsync(Guid touchpointId, DateTimeOffset now,
        CancellationToken cancellationToken);
    void Add(SurveyQrCode qrCode);
}

public sealed record QrTouchpoint(Guid Id, Guid LocationId);
