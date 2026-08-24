using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.PublicSurveys;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class PublicSurveyRepository(ApplicationDbContext dbContext) : IPublicSurveyRepository
{
    public Task<PublicQrContext?> ResolveAsync(string tokenHash, CancellationToken cancellationToken) =>
        (from qr in dbContext.SurveyQrCodes.IgnoreQueryFilters().AsNoTracking()
         join touchpoint in dbContext.Touchpoints.IgnoreQueryFilters().AsNoTracking()
             on qr.TouchpointId equals touchpoint.Id
         join location in dbContext.Locations.IgnoreQueryFilters().AsNoTracking()
             on touchpoint.LocationId equals location.Id
         join business in dbContext.Businesses.IgnoreQueryFilters().AsNoTracking()
             on location.BusinessId equals business.Id
         where qr.TokenHash == tokenHash && qr.TenantId == touchpoint.TenantId &&
             touchpoint.TenantId == location.TenantId
         select new PublicQrContext(qr, touchpoint.Id, touchpoint.Name, touchpoint.Type,
             touchpoint.IsActive, location.Id, location.Name, location.IsActive, business.Name))
        .SingleOrDefaultAsync(cancellationToken);

    public void AddSession(SurveySession session) => dbContext.SurveySessions.Add(session);
    public Task<SurveySession?> FindSessionAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.SurveySessions.IgnoreQueryFilters().AsNoTracking()
            .SingleOrDefaultAsync(x => x.AccessTokenHash == tokenHash, cancellationToken);
    public async Task<SubmissionLimitSnapshot> GetSubmissionLimitsAsync(Guid locationId,
        Guid touchpointId, string deviceIdentifierHash, string ipAddressHash, DateTimeOffset now,
        Guid? excludedSessionId, CancellationToken cancellationToken)
    {
        var completed = dbContext.SurveySessions.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompletedAtUtc != null &&
                (!excludedSessionId.HasValue || x.Id != excludedSessionId.Value));
        var dayThreshold = now.AddHours(-24);
        var deviceTouchpointCount = await completed.CountAsync(x =>
            x.TouchpointId == touchpointId && x.DeviceIdentifierHash == deviceIdentifierHash &&
            x.CompletedAtUtc >= dayThreshold, cancellationToken);
        var deviceLocationCount = await completed.CountAsync(x =>
            x.LocationId == locationId && x.DeviceIdentifierHash == deviceIdentifierHash &&
            x.CompletedAtUtc >= dayThreshold, cancellationToken);
        var hourThreshold = now.AddHours(-1);
        var ipLocationCount = await completed.CountAsync(x =>
            x.LocationId == locationId && x.IpAddressHash == ipAddressHash &&
            x.CompletedAtUtc >= hourThreshold, cancellationToken);
        return new(deviceTouchpointCount, deviceLocationCount, ipLocationCount);
    }
    public Task<bool> ReviewClickExistsAsync(Guid sessionId, CancellationToken cancellationToken) =>
        dbContext.ReviewLinkClicks.AnyAsync(x => x.SessionId == sessionId, cancellationToken);
    public void AddReviewClick(ReviewLinkClick click) => dbContext.ReviewLinkClicks.Add(click);
}
