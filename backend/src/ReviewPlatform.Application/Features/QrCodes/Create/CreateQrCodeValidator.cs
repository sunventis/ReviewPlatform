using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.QrCodes.Create;

public sealed class CreateQrCodeValidator : IRequestValidator<CreateQrCodeCommand>
{
    public IReadOnlyDictionary<string, string[]> Validate(CreateQrCodeCommand request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.TouchpointId == Guid.Empty)
            errors["touchpointId"] = ["Masa seçimi zorunludur."];
        return errors;
    }
}
