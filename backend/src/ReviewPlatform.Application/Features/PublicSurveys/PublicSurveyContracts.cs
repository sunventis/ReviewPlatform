using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.PublicSurveys;

public sealed record PublicQrContext(SurveyQrCode QrCode, Guid TouchpointId,
    string TouchpointName, TouchpointType TouchpointType, bool TouchpointActive,
    Guid LocationId, string LocationName, bool LocationActive, string BusinessName);

public sealed record ResolvedSurveyResponse(BusinessInfo Business, LocationInfo Location,
    TouchpointInfo Touchpoint, RatingScaleInfo RatingScale, string[] Categories, LegalInfo Legal);
public sealed record BusinessInfo(string BusinessName);
public sealed record LocationInfo(Guid LocationId, string LocationName);
public sealed record TouchpointInfo(Guid TouchpointId, string TouchpointName, TouchpointType TouchpointType);
public sealed record RatingScaleInfo(int Min, int Max);
public sealed record LegalInfo(string ConsentTextVersion, string PrivacyUrl, string DisclosureUrl);
public sealed record StartSurveySessionResponse(Guid Id, string SessionToken, DateTimeOffset ExpiresAtUtc);
public sealed record SubmissionLimitSnapshot(int DeviceTouchpointCount,
    int DeviceLocationCount, int IpLocationCount)
{
    public bool DeviceTouchpointLimitReached => DeviceTouchpointCount >= 1;
    public bool DeviceLocationLimitReached => DeviceLocationCount >= 2;
    public bool IpLocationLimitReached => IpLocationCount >= 5;
}

public interface IPublicSurveyRepository
{
    Task<PublicQrContext?> ResolveAsync(string tokenHash, CancellationToken cancellationToken);
    void AddSession(SurveySession session);
    Task<SurveySession?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken);
    Task<SubmissionLimitSnapshot> GetSubmissionLimitsAsync(Guid locationId, Guid touchpointId,
        string deviceIdentifierHash, string ipAddressHash, DateTimeOffset now,
        Guid? excludedSessionId, CancellationToken cancellationToken);
    Task<bool> ReviewClickExistsAsync(Guid sessionId, CancellationToken cancellationToken);
    void AddReviewClick(ReviewLinkClick click);
}
