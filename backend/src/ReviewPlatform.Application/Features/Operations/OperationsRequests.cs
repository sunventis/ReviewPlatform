using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Operations;

public sealed record GetOperationsSummaryQuery : IQuery<OperationsSummaryResponse>;
public sealed record ListOutboxQuery(bool DeadLetterOnly, int Page, int PageSize)
    : IQuery<OutboxListResponse>;
public sealed record RetryOutboxCommand(Guid Id) : ICommand<Result<bool>>;
public sealed record ListAuditLogsQuery(Guid? TenantId, string? EntityType, int Page, int PageSize)
    : IQuery<AuditLogListResponse>;
