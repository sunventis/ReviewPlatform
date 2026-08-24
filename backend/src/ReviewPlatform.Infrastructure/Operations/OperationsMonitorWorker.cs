using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewPlatform.Infrastructure.Persistence;

namespace ReviewPlatform.Infrastructure.Operations;

internal sealed class OperationsMonitorWorker(IServiceScopeFactory scopeFactory, IHttpClientFactory clients,
    IOptions<MonitoringOptions> options, ILogger<OperationsMonitorWorker> logger) : BackgroundService
{
    private readonly MonitoringOptions _options = options.Value;
    private string? _lastFingerprint;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(30, _options.CheckSeconds)));
        do
        {
            try { await CheckAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { logger.LogError(exception, "Operations monitoring check failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var query = db.OutboxMessages.IgnoreQueryFilters().AsNoTracking();
        var deadLetters = await query.CountAsync(x => x.DeadLetteredAtUtc != null, cancellationToken);
        var delayed = await query.CountAsync(x => x.ProcessedAtUtc == null && x.DeadLetteredAtUtc == null &&
                                                   x.CreatedAtUtc < DateTimeOffset.UtcNow.AddMinutes(-5), cancellationToken);
        var fingerprint = $"{deadLetters}:{delayed}";
        if (deadLetters == 0 && delayed == 0) { _lastFingerprint = null; return; }
        logger.LogCritical("Operations alert: {DeadLetters} dead-letter, {Delayed} delayed outbox messages.", deadLetters, delayed);
        if (fingerprint == _lastFingerprint || string.IsNullOrWhiteSpace(_options.AlertWebhookUrl)) return;
        var response = await clients.CreateClient("operations-alerts").PostAsJsonAsync(_options.AlertWebhookUrl,
            new { service = "NPlatform.Api", severity = deadLetters > 0 ? "critical" : "warning", deadLetters, delayed, occurredAtUtc = DateTimeOffset.UtcNow }, cancellationToken);
        response.EnsureSuccessStatusCode();
        _lastFingerprint = fingerprint;
    }
}
