using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Application.Features.PublicSurveys;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Application.Features.Feedback.Submit;

public sealed class SubmitFeedbackCommandHandler(ISubmitFeedbackRepository repository,
    ISecureTokenService tokens, ITenantContextInitializer tenantInitializer, IClock clock)
    : IRequestHandler<SubmitFeedbackCommand, Result<SubmitFeedbackResponse>>
{
    public async Task<Result<SubmitFeedbackResponse>> Handle(SubmitFeedbackCommand request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var session = await repository.FindSessionAsync(tokens.Hash(request.SessionToken), cancellationToken);
        if (session is null || !session.CanSubmit(now))
            return Result<SubmitFeedbackResponse>.Failure(new Error("survey.session_invalid",
                "Anket oturumu geçersiz, süresi dolmuş veya daha önce tamamlanmış.", ErrorType.Validation));

        tenantInitializer.Set(session.TenantId);
        if (await repository.FeedbackExistsAsync(session.Id, cancellationToken))
            return Result<SubmitFeedbackResponse>.Failure(new Error("feedback.duplicate",
                "Bu oturum için daha önce geri bildirim gönderilmiş.", ErrorType.Conflict));

        if (string.IsNullOrWhiteSpace(session.DeviceIdentifierHash) ||
            string.IsNullOrWhiteSpace(session.IpAddressHash))
            return Result<SubmitFeedbackResponse>.Failure(new Error("survey.device_invalid",
                "Cihaz doğrulaması tamamlanamadı. QR kodu yeniden okutarak tekrar deneyin.",
                ErrorType.Validation));
        var limits = await repository.GetSubmissionLimitsAsync(session.LocationId,
            session.TouchpointId, session.DeviceIdentifierHash, session.IpAddressHash, now,
            session.Id, cancellationToken);
        var limitError = SubmissionLimitPolicy.GetError(limits);
        if (limitError is not null)
            return Result<SubmitFeedbackResponse>.Failure(limitError);

        var feedback = new CustomerFeedback(Guid.NewGuid(), session.TenantId, session.Id,
            session.LocationId, session.TouchpointId, request.Rating, request.Message,
            request.ContactEmail, request.ContactPhone, request.ContactConsent, now,
            SubmitFeedbackValidator.CurrentConsentTextVersion);
        repository.AddFeedback(feedback);
        foreach (var category in request.Categories?.Distinct() ?? [])
            repository.AddCategory(new FeedbackCategoryTag(session.TenantId, feedback.Id, category));
        repository.QueueSubmittedNotification(session.TenantId, feedback.Id, now);
        session.Complete(now);

        var routing = await repository.GetRoutingAsync(session.LocationId, cancellationToken);
        var googleReviewUrl = request.Rating <= 3 || string.IsNullOrWhiteSpace(routing?.GooglePlaceId)
            ? null
            : $"https://search.google.com/local/writereview?placeid={Uri.EscapeDataString(routing.GooglePlaceId)}";
        var whatsappDigits = string.IsNullOrWhiteSpace(routing?.WhatsappNumber)
            ? null
            : new string(routing.WhatsappNumber.Where(char.IsDigit).ToArray());
        return Result<SubmitFeedbackResponse>.Success(new SubmitFeedbackResponse(feedback.Id,
            feedback.Status, googleReviewUrl,
            request.Rating <= 3 && !string.IsNullOrWhiteSpace(whatsappDigits)
                ? $"https://wa.me/{whatsappDigits}"
                : null));
    }
}
