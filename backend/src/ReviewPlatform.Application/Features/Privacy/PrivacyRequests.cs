using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Privacy;

public sealed record AnonymizeFeedbackCommand(Guid FeedbackId, Guid ActorId)
    : ICommand<Result<bool>>, ITransactionalCommand;
public sealed record ExportTenantDataCommand(Guid ActorId)
    : ICommand<Result<TenantExportResponse>>, ITransactionalCommand;
