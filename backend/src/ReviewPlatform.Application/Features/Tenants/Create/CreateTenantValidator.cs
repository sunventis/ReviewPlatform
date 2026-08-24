using System.Net.Mail;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Tenants.Create;

public sealed class CreateTenantValidator : IRequestValidator<CreateTenantCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateTenantCommand request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name)) errors["name"] = ["İşletme adı zorunludur."];
        if (string.IsNullOrWhiteSpace(request.Slug) ||
            request.Slug.Any(x => !char.IsAsciiLetterOrDigit(x) && x != '-'))
            errors["slug"] = ["İşletme kodu yalnızca küçük harf, rakam ve tire içerebilir."];
        if (!MailAddress.TryCreate(request.OwnerEmail, out _))
            errors["ownerEmail"] = ["Geçerli bir işletme sahibi e-postası zorunludur."];
        if (string.IsNullOrWhiteSpace(request.OwnerDisplayName))
            errors["ownerDisplayName"] = ["İşletme sahibinin adı zorunludur."];
        return errors;
    }
}
