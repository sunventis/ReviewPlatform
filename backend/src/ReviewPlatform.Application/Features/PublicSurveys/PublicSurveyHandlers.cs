using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Features.Feedback.Submit;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Application.Features.PublicSurveys;

public sealed class ResolveSurveyQueryHandler(IPublicSurveyRepository repository,
    ISecureTokenService tokens, IClock clock)
    : IRequestHandler<ResolveSurveyQuery, Result<ResolvedSurveyResponse>>
{
    public async Task<Result<ResolvedSurveyResponse>> Handle(ResolveSurveyQuery request,
        CancellationToken cancellationToken)
    {
        var context = await ResolveValidAsync(repository, tokens, clock, request.QrToken,
            cancellationToken);
        if (context is null) return Result<ResolvedSurveyResponse>.Failure(new Error("survey.not_found",
            "Anket bulunamadı veya artık aktif değil.", ErrorType.NotFound));
        return Result<ResolvedSurveyResponse>.Success(new(
            new(context.BusinessName), new(context.LocationId, context.LocationName),
            new(context.TouchpointId, context.TouchpointName, context.TouchpointType),
            new(1, 5), Enum.GetNames<FeedbackCategory>(),
            new(SubmitFeedbackValidator.CurrentConsentTextVersion, "/privacy", "/disclosure")));
    }

    internal static async Task<PublicQrContext?> ResolveValidAsync(IPublicSurveyRepository repository,
        ISecureTokenService tokens, IClock clock, string rawToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken) || rawToken.Length > 256) return null;
        var context = await repository.ResolveAsync(tokens.Hash(rawToken), cancellationToken);
        return context is not null && context.QrCode.CanBeUsed(clock.UtcNow) &&
            context.TouchpointActive && context.LocationActive ? context : null;
    }
}

public sealed class StartSurveySessionCommandHandler(IPublicSurveyRepository repository,
    ISecureTokenService tokens, IAbuseSignalHasher abuseSignalHasher,
    ITenantContextInitializer tenantInitializer, IClock clock)
    : IRequestHandler<StartSurveySessionCommand, Result<StartSurveySessionResponse>>
{
    public async Task<Result<StartSurveySessionResponse>> Handle(StartSurveySessionCommand request,
        CancellationToken cancellationToken)
    {
        var context = await ResolveSurveyQueryHandler.ResolveValidAsync(repository, tokens, clock,
            request.QrToken, cancellationToken);
        if (context is null) return Result<StartSurveySessionResponse>.Failure(new Error("survey.not_found",
            "Anket bulunamadı veya artık aktif değil.", ErrorType.NotFound));
        tenantInitializer.Set(context.QrCode.TenantId);
        var now = clock.UtcNow;
        var deviceIdentifierHash = abuseSignalHasher.HashDeviceIdentifier(request.DeviceIdentifier);
        var ipAddressHash = abuseSignalHasher.HashIpAddress(request.IpAddress);
        var limits = await repository.GetSubmissionLimitsAsync(context.LocationId,
            context.TouchpointId, deviceIdentifierHash, ipAddressHash, now, null,
            cancellationToken);
        var limitError = SubmissionLimitPolicy.GetError(limits);
        if (limitError is not null)
            return Result<StartSurveySessionResponse>.Failure(limitError);
        var rawToken = tokens.Generate();
        var session = new SurveySession(Guid.NewGuid(), context.QrCode.TenantId, context.QrCode.Id,
            context.LocationId, context.TouchpointId, tokens.Hash(rawToken), deviceIdentifierHash,
            ipAddressHash, now.AddMinutes(30), now);
        repository.AddSession(session);
        return Result<StartSurveySessionResponse>.Success(new(session.Id, rawToken, session.ExpiresAtUtc));
    }
}

public static class SubmissionLimitPolicy
{
    public static Error? GetError(SubmissionLimitSnapshot limits)
    {
        if (limits.DeviceTouchpointLimitReached)
            return new Error("survey.device_touchpoint_limit",
                "Bu masa için son 24 saat içinde zaten değerlendirme yaptınız. Teşekkür ederiz.",
                ErrorType.Conflict);
        if (limits.DeviceLocationLimitReached)
            return new Error("survey.device_location_limit",
                "Bu şube için günlük değerlendirme sınırına ulaştınız. Daha sonra tekrar deneyebilirsiniz.",
                ErrorType.Conflict);
        return limits.IpLocationLimitReached
            ? new Error("survey.network_location_limit",
                "Bu ağdan kısa süre içinde çok sayıda değerlendirme gönderildi. Lütfen daha sonra tekrar deneyin.",
                ErrorType.Conflict)
            : null;
    }
}

public sealed class TrackReviewLinkClickCommandHandler(IPublicSurveyRepository repository,
    ISecureTokenService tokens, ITenantContextInitializer tenantInitializer, IClock clock)
    : IRequestHandler<TrackReviewLinkClickCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(TrackReviewLinkClickCommand request,
        CancellationToken cancellationToken)
    {
        var session = await repository.FindSessionAsync(tokens.Hash(request.SessionToken), cancellationToken);
        if (session is null || !session.CompletedAtUtc.HasValue)
            return Result<bool>.Failure(new Error("survey.session_not_found",
                "Tamamlanan anket oturumu bulunamadı.", ErrorType.NotFound));
        tenantInitializer.Set(session.TenantId);
        if (!await repository.ReviewClickExistsAsync(session.Id, cancellationToken))
            repository.AddReviewClick(new ReviewLinkClick(Guid.NewGuid(), session.TenantId,
                session.Id, session.LocationId, clock.UtcNow));
        return Result<bool>.Success(true);
    }
}
