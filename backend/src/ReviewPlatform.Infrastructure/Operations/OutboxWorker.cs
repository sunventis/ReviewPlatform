using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Infrastructure.Persistence;

namespace ReviewPlatform.Infrastructure.Operations;

public sealed class OutboxWorker(IServiceScopeFactory scopeFactory, IOptions<OutboxOptions> options,
    IClock clock, ILogger<OutboxWorker> logger) : BackgroundService
{
    private readonly OutboxOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(2, _options.PollSeconds)));
        do
        {
            try { while (await ProcessOneAsync(stoppingToken)) { } }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { logger.LogError(exception, "Outbox processing cycle failed."); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task<bool> ProcessOneAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = clock.UtcNow;
        var candidate = await db.OutboxMessages.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.ProcessedAtUtc == null && x.DeadLetteredAtUtc == null && x.NextAttemptAtUtc <= now &&
                        (x.LockedUntilUtc == null || x.LockedUntilUtc < now))
            .OrderBy(x => x.CreatedAtUtc).Select(x => new { x.Id, x.TenantId }).FirstOrDefaultAsync(cancellationToken);
        if (candidate is null) return false;

        var lockId = Guid.NewGuid().ToString("N");
        var claimed = await db.OutboxMessages.IgnoreQueryFilters().Where(x => x.Id == candidate.Id &&
                x.ProcessedAtUtc == null && x.DeadLetteredAtUtc == null &&
                (x.LockedUntilUtc == null || x.LockedUntilUtc < now))
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.LockId, lockId)
                .SetProperty(x => x.LockedUntilUtc, now.AddSeconds(_options.LockSeconds)), cancellationToken);
        if (claimed == 0) return true;

        scope.ServiceProvider.GetRequiredService<ITenantContextInitializer>().Set(candidate.TenantId);
        var message = await db.OutboxMessages.SingleAsync(x => x.Id == candidate.Id, cancellationToken);
        try
        {
            await DispatchAsync(message, scope.ServiceProvider, cancellationToken);
            message.Complete(clock.UtcNow);
        }
        catch (Exception exception)
        {
            var exponentialMinutes = Math.Min(60, Math.Pow(2, message.AttemptCount));
            message.Fail(exception.Message, clock.UtcNow, _options.MaxAttempts, TimeSpan.FromMinutes(exponentialMinutes));
            logger.LogWarning(exception, "Outbox message {MessageId} failed on attempt {Attempt}.", message.Id, message.AttemptCount);
        }
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static async Task DispatchAsync(OutboxMessage message, IServiceProvider services,
        CancellationToken cancellationToken)
    {
        if (message.Type == "EmailNotification")
        {
            var email = JsonSerializer.Deserialize<EmailNotificationPayload>(message.Payload)
                ?? throw new InvalidOperationException("Email payload is invalid.");
            await services.GetRequiredService<EmailSender>()
                .SendAsync(email.Recipient, email.Subject, email.Body, cancellationToken);
            return;
        }
        if (message.Type != "FeedbackSubmitted") throw new InvalidOperationException($"Unknown outbox type: {message.Type}");
        var payload = JsonSerializer.Deserialize<FeedbackSubmittedPayload>(message.Payload)
            ?? throw new InvalidOperationException("Outbox payload is invalid.");
        var db = services.GetRequiredService<ApplicationDbContext>();
        var feedback = await db.Feedback.AsNoTracking().SingleAsync(x => x.Id == payload.FeedbackId, cancellationToken);
        var location = await db.Locations.AsNoTracking().SingleAsync(x => x.Id == feedback.LocationId, cancellationToken);
        var ownerIds = db.TenantMemberships.AsNoTracking()
            .Where(x => x.Role == TenantRole.TenantOwner && x.IsActive).Select(x => x.UserId);
        var recipients = await db.Users.AsNoTracking().Where(x => ownerIds.Contains(x.Id) && x.Email != null)
            .Select(x => x.Email!).ToListAsync(cancellationToken);
        var sender = services.GetRequiredService<EmailSender>();
        foreach (var recipient in recipients)
            await sender.SendAsync(recipient, $"Yeni müşteri değerlendirmesi: {feedback.Rating}/5",
                $"{location.Name} şubesine {feedback.Rating}/5 puanlı yeni değerlendirme geldi. Panelden inceleyebilirsiniz.", cancellationToken);
    }

    public sealed record FeedbackSubmittedPayload(Guid FeedbackId);
    public sealed record EmailNotificationPayload(string Recipient, string Subject, string Body);
}
