using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;

namespace ReviewPlatform.Application.Features.Operations;

public sealed class GetOperationsSummaryQueryHandler(IOperationsRepository repository, IClock clock)
    : IRequestHandler<GetOperationsSummaryQuery, OperationsSummaryResponse>
{
    public async Task<OperationsSummaryResponse> Handle(GetOperationsSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var snapshot = await repository.GetSummarySnapshotAsync(cancellationToken);
        var alerts = new List<OperationsAlertDto>();
        if (snapshot.DeadLetters > 0)
            alerts.Add(new("critical", "outbox_dead_letters",
                $"{snapshot.DeadLetters} ileti teslim edilemedi."));
        if (snapshot.OldestPending < now.AddMinutes(-5))
            alerts.Add(new("warning", "outbox_delay", "Outbox gecikmesi 5 dakikayı aştı."));
        if (snapshot.BackupEnabled && (!snapshot.LatestBackup.HasValue ||
                snapshot.LatestBackup < now.AddHours(-26)))
            alerts.Add(new("critical", "backup_stale", "Son başarılı yedek 26 saatten eski veya bulunamadı."));
        return new(now, new(snapshot.Pending, snapshot.DeadLetters, snapshot.OldestPending),
            new(snapshot.BackupEnabled, snapshot.LatestBackup), alerts);
    }
}

public sealed class ListOutboxQueryHandler(IOperationsRepository repository)
    : IRequestHandler<ListOutboxQuery, OutboxListResponse>
{
    public Task<OutboxListResponse> Handle(ListOutboxQuery request,
        CancellationToken cancellationToken) => repository.ListOutboxAsync(request.DeadLetterOnly,
        Math.Max(1, request.Page), Math.Clamp(request.PageSize, 1, 100), cancellationToken);
}

public sealed class RetryOutboxCommandHandler(IOperationsRepository repository, IClock clock)
    : IRequestHandler<RetryOutboxCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RetryOutboxCommand request,
        CancellationToken cancellationToken) => await repository.RetryOutboxAsync(request.Id,
        clock.UtcNow, cancellationToken) ? Result<bool>.Success(true) : Result<bool>.Failure(
        new Error("outbox.not_found", "Bekleyen bildirim kaydı bulunamadı.", ErrorType.NotFound));
}

public sealed class ListAuditLogsQueryHandler(IOperationsRepository repository)
    : IRequestHandler<ListAuditLogsQuery, AuditLogListResponse>
{
    public Task<AuditLogListResponse> Handle(ListAuditLogsQuery request,
        CancellationToken cancellationToken) => repository.ListAuditLogsAsync(request.TenantId,
        request.EntityType?.Trim(), Math.Max(1, request.Page), Math.Clamp(request.PageSize, 1, 100),
        cancellationToken);
}
