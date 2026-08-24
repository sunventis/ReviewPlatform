using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.QrCodes.Create;

public sealed record CreateQrCodeCommand(Guid TouchpointId, DateTimeOffset? ExpiresAtUtc)
    : ICommand<Result<CreateQrCodeResponse>>, ITransactionalCommand;

public sealed record CreateQrCodeResponse(Guid Id, Guid TouchpointId, string TokenPrefix,
    DateTimeOffset? ExpiresAtUtc, string SurveyUrl);
