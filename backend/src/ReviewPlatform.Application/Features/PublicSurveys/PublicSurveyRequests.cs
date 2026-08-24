using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.PublicSurveys;

public sealed record ResolveSurveyQuery(string QrToken) : IQuery<Result<ResolvedSurveyResponse>>;
public sealed record StartSurveySessionCommand(string QrToken, string DeviceIdentifier, string IpAddress)
    : ICommand<Result<StartSurveySessionResponse>>, ITransactionalCommand;
public sealed record TrackReviewLinkClickCommand(string SessionToken)
    : ICommand<Result<bool>>, ITransactionalCommand;

public sealed class StartSurveySessionValidator : IRequestValidator<StartSurveySessionCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(StartSurveySessionCommand request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.QrToken))
            errors["qrToken"] = ["QR kod bilgisi zorunludur."];
        if (string.IsNullOrWhiteSpace(request.DeviceIdentifier) || request.DeviceIdentifier.Length > 100)
            errors["deviceIdentifier"] = ["Cihaz doğrulama bilgisi geçersizdir."];
        if (string.IsNullOrWhiteSpace(request.IpAddress) || request.IpAddress.Length > 64)
            errors["ipAddress"] = ["Bağlantı doğrulama bilgisi geçersizdir."];
        return errors;
    }
}

public sealed class TrackReviewLinkClickValidator : IRequestValidator<TrackReviewLinkClickCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(TrackReviewLinkClickCommand request) =>
        string.IsNullOrWhiteSpace(request.SessionToken)
            ? new Dictionary<string, string[]> { ["sessionToken"] = ["Oturum bilgisi zorunludur."] }
            : new Dictionary<string, string[]>();
}
