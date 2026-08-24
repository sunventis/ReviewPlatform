using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ReviewPlatform.Application.Features.Operations;
using ReviewPlatform.Infrastructure.Operations;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class OperationsRepository(ApplicationDbContext dbContext,
    IOptions<BackupOptions> backupOptions) : IOperationsRepository
{
    private readonly BackupOptions _backup = backupOptions.Value;

    public async Task<OperationsDataSnapshot> GetSummarySnapshotAsync(
        CancellationToken cancellationToken)
    {
        var outbox = dbContext.OutboxMessages.IgnoreQueryFilters().AsNoTracking();
        var pending = await outbox.CountAsync(x => x.ProcessedAtUtc == null &&
            x.DeadLetteredAtUtc == null, cancellationToken);
        var deadLetters = await outbox.CountAsync(x => x.DeadLetteredAtUtc != null,
            cancellationToken);
        var oldestPending = await outbox.Where(x => x.ProcessedAtUtc == null &&
            x.DeadLetteredAtUtc == null).MinAsync(x => (DateTimeOffset?)x.CreatedAtUtc,
            cancellationToken);
        DateTimeOffset? latestBackup = null;
        if (_backup.Enabled && Directory.Exists(_backup.Directory))
        {
            var latest = Directory.EnumerateFiles(_backup.Directory, "*.bak")
                .Select(File.GetLastWriteTimeUtc).OrderDescending().FirstOrDefault();
            if (latest != default) latestBackup = new DateTimeOffset(latest, TimeSpan.Zero);
        }
        return new(pending, deadLetters, oldestPending, _backup.Enabled, latestBackup);
    }

    public async Task<OutboxListResponse> ListOutboxAsync(bool deadLetterOnly, int page,
        int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.OutboxMessages.IgnoreQueryFilters().AsNoTracking();
        if (deadLetterOnly) query = query.Where(x => x.DeadLetteredAtUtc != null);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).Select(x => new OutboxItemDto(x.Id,
                x.TenantId, x.Type, x.AttemptCount, x.CreatedAtUtc, x.NextAttemptAtUtc,
                x.ProcessedAtUtc, x.DeadLetteredAtUtc, x.LastError)).ToListAsync(cancellationToken);
        return new(page, pageSize, total, items);
    }

    public async Task<bool> RetryOutboxAsync(Guid id, DateTimeOffset now,
        CancellationToken cancellationToken) => await dbContext.OutboxMessages.IgnoreQueryFilters()
        .Where(x => x.Id == id && x.ProcessedAtUtc == null).ExecuteUpdateAsync(setters => setters
            .SetProperty(x => x.DeadLetteredAtUtc, (DateTimeOffset?)null)
            .SetProperty(x => x.NextAttemptAtUtc, now)
            .SetProperty(x => x.LockId, (string?)null)
            .SetProperty(x => x.LockedUntilUtc, (DateTimeOffset?)null), cancellationToken) > 0;

    public async Task<AuditLogListResponse> ListAuditLogsAsync(Guid? tenantId,
        string? entityType, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.AuditLogs.IgnoreQueryFilters().AsNoTracking();
        if (tenantId.HasValue) query = query.Where(x => x.TenantId == tenantId.Value);
        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(x => x.EntityType == entityType);
        var total = await query.CountAsync(cancellationToken);
        var logs = await query.OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var tenantIds = logs.Select(x => x.TenantId).Distinct().ToArray();
        var userIds = logs.Where(x => x.UserId.HasValue).Select(x => x.UserId!.Value)
            .Distinct().ToArray();
        var tenantNames = await dbContext.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(x => tenantIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);
        var businesses = await dbContext.Businesses.IgnoreQueryFilters().AsNoTracking()
            .Where(x => tenantIds.Contains(x.TenantId))
            .Select(x => new { x.TenantId, x.Name })
            .ToListAsync(cancellationToken);
        var businessNames = businesses.GroupBy(x => x.TenantId)
            .ToDictionary(x => x.Key, x => (IReadOnlyList<string>)x.Select(y => y.Name)
                .Distinct().OrderBy(y => y).ToArray());
        var actorNames = await dbContext.Users.AsNoTracking()
            .Where(x => userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName, cancellationToken);
        var items = logs.Select(x => new AuditLogItemDto(x.Id, x.TenantId,
            tenantNames.GetValueOrDefault(x.TenantId, "Bilinmeyen işletme hesabı"),
            businessNames.GetValueOrDefault(x.TenantId, []), x.UserId,
            x.UserId.HasValue ? actorNames.GetValueOrDefault(x.UserId.Value) : null,
            x.Action, x.EntityType, x.EntityId, x.ChangesJson, x.CorrelationId,
            x.IpAddress, x.CreatedAtUtc)).ToList();
        return new(page, pageSize, total, items);
    }
}
