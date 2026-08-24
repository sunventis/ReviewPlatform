using System.Net.Mail;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Feedback.Submit;

public sealed class SubmitFeedbackValidator : IRequestValidator<SubmitFeedbackCommand>
{
    public const string CurrentConsentTextVersion = "2026-08-22";

    public IReadOnlyDictionary<string, string[]> Validate(SubmitFeedbackCommand request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.SessionToken))
            errors["sessionToken"] = ["Oturum bilgisi zorunludur."];
        if (request.Rating is < 1 or > 5)
            errors["rating"] = ["Puan 1 ile 5 arasında olmalıdır."];
        if (request.Message?.Length > 1000)
            errors["message"] = ["Yorum en fazla 1000 karakter olabilir."];
        if (!string.IsNullOrWhiteSpace(request.ContactEmail) &&
            !MailAddress.TryCreate(request.ContactEmail, out _))
            errors["contactEmail"] = ["E-posta adresi geçersizdir."];
        if (!request.ContactConsent && (!string.IsNullOrWhiteSpace(request.ContactEmail) ||
            !string.IsNullOrWhiteSpace(request.ContactPhone)))
            errors["contactConsent"] = ["İletişim bilgileri için iletişim izni vermelisiniz."];
        if (request.ContactConsent && request.ConsentTextVersion != CurrentConsentTextVersion)
            errors["consentTextVersion"] = ["Açık rıza metni sürümü geçersizdir."];
        if (request.Categories?.Any(x => !Enum.IsDefined(x)) == true)
            errors["categories"] = ["Seçilen konulardan biri veya birkaçı geçersizdir."];
        return errors;
    }
}
