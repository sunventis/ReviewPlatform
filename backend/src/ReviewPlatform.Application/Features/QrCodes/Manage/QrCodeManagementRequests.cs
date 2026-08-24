using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.QrCodes.Manage;

public sealed record ListQrCodesQuery(Guid? TouchpointId)
    : IQuery<Result<IReadOnlyList<QrCodeDto>>>;
public sealed record RevokeQrCodeCommand(Guid Id)
    : ICommand<Result<bool>>, ITransactionalCommand;
