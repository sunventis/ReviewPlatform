using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.Privacy;

public sealed record ExportBusinessDto(Guid Id, Guid TenantId, string Name, string Slug,
    bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset? UpdatedAtUtc);
public sealed record ExportLocationDto(Guid Id, Guid TenantId, Guid BusinessId, string Name,
    string? GooglePlaceId, string? WhatsappNumber, bool IsActive, DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
public sealed record ExportTouchpointDto(Guid Id, Guid TenantId, Guid LocationId, string Name,
    string Code, TouchpointType Type, bool IsActive, DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
public sealed record ExportUserDto(Guid Id, TenantRole Role, bool AllLocations, bool IsActive,
    Guid UserId, string Email, string DisplayName);
public sealed record ExportFeedbackDto(Guid Id, Guid LocationId, Guid TouchpointId, int Rating,
    string? Message, string? ContactEmail, string? ContactPhone, bool ContactConsent,
    string? ConsentTextVersion, FeedbackStatus Status, DateTimeOffset CreatedAtUtc,
    DateTimeOffset? AnonymizedAtUtc);
public sealed record TenantExportResponse(DateTimeOffset ExportedAtUtc, string FormatVersion,
    string ControllerScope, IReadOnlyList<ExportBusinessDto> Businesses,
    IReadOnlyList<ExportLocationDto> Locations, IReadOnlyList<ExportTouchpointDto> Touchpoints,
    IReadOnlyList<ExportUserDto> Users, IReadOnlyList<ExportFeedbackDto> Feedback);

public sealed record TenantExportData(IReadOnlyList<ExportBusinessDto> Businesses,
    IReadOnlyList<ExportLocationDto> Locations, IReadOnlyList<ExportTouchpointDto> Touchpoints,
    IReadOnlyList<ExportUserDto> Users, IReadOnlyList<ExportFeedbackDto> Feedback);

public interface IPrivacyRepository
{
    Task<CustomerFeedback?> FindFeedbackAsync(Guid feedbackId, CancellationToken cancellationToken);
    Task<bool> CanUserAccessLocationAsync(Guid userId, Guid locationId,
        CancellationToken cancellationToken);
    Task<int> CountFeedbackAsync(CancellationToken cancellationToken);
    Task<TenantExportData> GetTenantExportAsync(CancellationToken cancellationToken);
    void AddExportAudit(Guid tenantId, Guid actorId, DateTimeOffset now);
}
