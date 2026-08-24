namespace ReviewPlatform.Application.Features.Operations;

public sealed record OperationsDataSnapshot(int Pending, int DeadLetters,
    DateTimeOffset? OldestPending, bool BackupEnabled, DateTimeOffset? LatestBackup);
public sealed record OperationsAlertDto(string Severity, string Code, string Message);
public sealed record OutboxSummaryDto(int Pending, int DeadLetters, DateTimeOffset? OldestPending);
public sealed record BackupSummaryDto(bool Enabled, DateTimeOffset? LatestBackup);
public sealed record OperationsSummaryResponse(DateTimeOffset GeneratedAtUtc, OutboxSummaryDto Outbox,
    BackupSummaryDto Backup, IReadOnlyList<OperationsAlertDto> Alerts);

public sealed record OutboxItemDto(Guid Id, Guid TenantId, string Type, int AttemptCount,
    DateTimeOffset CreatedAtUtc, DateTimeOffset NextAttemptAtUtc, DateTimeOffset? ProcessedAtUtc,
    DateTimeOffset? DeadLetteredAtUtc, string? LastError);
public sealed record OutboxListResponse(int Page, int PageSize, int Total,
    IReadOnlyList<OutboxItemDto> Items);

public sealed record AuditLogItemDto(Guid Id, Guid TenantId, string TenantName,
    IReadOnlyList<string> BusinessNames, Guid? UserId, string? ActorName, string Action,
    string EntityType, string EntityId, string? ChangesJson, string? CorrelationId,
    string? IpAddress, DateTimeOffset CreatedAtUtc);
public sealed record AuditLogListResponse(int Page, int PageSize, int Total,
    IReadOnlyList<AuditLogItemDto> Items);

public interface IOperationsRepository
{
    Task<OperationsDataSnapshot> GetSummarySnapshotAsync(CancellationToken cancellationToken);
    Task<OutboxListResponse> ListOutboxAsync(bool deadLetterOnly, int page, int pageSize,
        CancellationToken cancellationToken);
    Task<bool> RetryOutboxAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken);
    Task<AuditLogListResponse> ListAuditLogsAsync(Guid? tenantId, string? entityType,
        int page, int pageSize, CancellationToken cancellationToken);
}
