using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Infrastructure.Persistence;

namespace ReviewPlatform.Infrastructure.Operations;

internal sealed class DataRetentionWorker(IServiceScopeFactory scopes, IOptions<DataRetentionOptions> options,
    IClock clock, ILogger<DataRetentionWorker> logger) : BackgroundService
{
    private readonly DataRetentionOptions _options = options.Value;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = clock.UtcNow;
            var next = new DateTimeOffset(now.Year, now.Month, now.Day, _options.RunHourUtc, 0, 0, TimeSpan.Zero);
            if (next <= now) next = next.AddDays(1);
            await Task.Delay(next - now, stoppingToken);
            try { await RunAsync(stoppingToken); }
            catch (Exception exception) { logger.LogError(exception, "Data retention cycle failed."); }
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        Guid[] tenantIds;
        await using (var scope = scopes.CreateAsyncScope())
            tenantIds = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Tenants.AsNoTracking()
                .Select(x => x.Id).ToArrayAsync(cancellationToken);
        foreach (var tenantId in tenantIds)
        {
            await using var scope = scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ITenantContextInitializer>().Set(tenantId);
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var threshold = clock.UtcNow.AddDays(-Math.Max(1, _options.FeedbackPersonalDataDays));
            var records = await db.Feedback.Where(x => x.AnonymizedAtUtc == null && x.CreatedAtUtc < threshold &&
                (x.ContactEmail != null || x.ContactPhone != null || x.Message != null)).Take(500).ToListAsync(cancellationToken);
            foreach (var feedback in records) feedback.Anonymize(clock.UtcNow);
            var abuseSignalThreshold = clock.UtcNow.AddDays(-30);
            var sessions = await db.SurveySessions.Where(x => x.CreatedAtUtc < abuseSignalThreshold &&
                (x.DeviceIdentifierHash != null || x.IpAddressHash != null)).Take(500)
                .ToListAsync(cancellationToken);
            foreach (var session in sessions) session.ClearAbusePreventionSignals(clock.UtcNow);
            if (records.Count > 0 || sessions.Count > 0)
            {
                await db.SaveChangesAsync(cancellationToken);
                logger.LogInformation(
                    "Anonymized {FeedbackCount} feedback records and cleared {SessionCount} abuse signals for tenant {TenantId}.",
                    records.Count, sessions.Count, tenantId);
            }
        }
    }
}
