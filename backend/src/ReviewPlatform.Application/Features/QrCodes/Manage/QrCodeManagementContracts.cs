using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.QrCodes.Manage;

public sealed record QrCodeDto(Guid Id, Guid TouchpointId, string TokenPrefix, bool IsActive,
    DateTimeOffset? ExpiresAtUtc, DateTimeOffset? RevokedAtUtc, DateTimeOffset CreatedAtUtc);

public interface IQrCodeManagementRepository
{
    Task<IReadOnlyList<QrCodeDto>> ListForCurrentUserAsync(Guid? touchpointId,
        CancellationToken cancellationToken);
    Task<Guid?> FindTouchpointLocationAsync(Guid touchpointId, CancellationToken cancellationToken);
    Task<(SurveyQrCode QrCode, Guid LocationId)?> FindWithLocationAsync(Guid id,
        CancellationToken cancellationToken);
}
