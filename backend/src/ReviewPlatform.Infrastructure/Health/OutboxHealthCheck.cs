using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ReviewPlatform.Infrastructure.Persistence;

namespace ReviewPlatform.Infrastructure.Health;

internal sealed class OutboxHealthCheck(ApplicationDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var query = db.OutboxMessages.IgnoreQueryFilters().AsNoTracking();
        var deadLetters = await query.CountAsync(x => x.DeadLetteredAtUtc != null, cancellationToken);
        if (deadLetters > 0) return HealthCheckResult.Unhealthy($"{deadLetters} dead-letter outbox message(s).");
        var oldest = await query.Where(x => x.ProcessedAtUtc == null && x.DeadLetteredAtUtc == null)
            .MinAsync(x => (DateTimeOffset?)x.CreatedAtUtc, cancellationToken);
        if (oldest < DateTimeOffset.UtcNow.AddMinutes(-5))
            return HealthCheckResult.Degraded("Outbox processing is delayed by more than five minutes.");
        return HealthCheckResult.Healthy();
    }
}
