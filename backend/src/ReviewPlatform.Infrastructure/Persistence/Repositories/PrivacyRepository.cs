using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Privacy;
using ReviewPlatform.Domain.Auditing;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class PrivacyRepository(ApplicationDbContext dbContext) : IPrivacyRepository
{
    public Task<CustomerFeedback?> FindFeedbackAsync(Guid feedbackId,
        CancellationToken cancellationToken) => dbContext.Feedback
        .SingleOrDefaultAsync(x => x.Id == feedbackId, cancellationToken);

    public async Task<bool> CanUserAccessLocationAsync(Guid userId, Guid locationId,
        CancellationToken cancellationToken)
    {
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, cancellationToken);
        if (membership is null) return false;
        if (membership.Role == TenantRole.TenantOwner || membership.AllLocations) return true;
        return await dbContext.UserLocationAccesses.AnyAsync(x =>
            x.MembershipId == membership.Id && x.LocationId == locationId, cancellationToken);
    }

    public Task<int> CountFeedbackAsync(CancellationToken cancellationToken) =>
        dbContext.Feedback.CountAsync(cancellationToken);

    public async Task<TenantExportData> GetTenantExportAsync(CancellationToken cancellationToken)
    {
        var businesses = await dbContext.Businesses.AsNoTracking().Select(x =>
            new ExportBusinessDto(x.Id, x.TenantId, x.Name, x.Slug, x.IsActive,
                x.CreatedAtUtc, x.UpdatedAtUtc)).ToListAsync(cancellationToken);
        var locations = await dbContext.Locations.AsNoTracking().Select(x =>
            new ExportLocationDto(x.Id, x.TenantId, x.BusinessId, x.Name, x.GooglePlaceId,
                x.WhatsappNumber, x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
        var touchpoints = await dbContext.Touchpoints.AsNoTracking().Select(x =>
            new ExportTouchpointDto(x.Id, x.TenantId, x.LocationId, x.Name, x.Code, x.Type,
                x.IsActive, x.CreatedAtUtc, x.UpdatedAtUtc)).ToListAsync(cancellationToken);
        var feedback = await dbContext.Feedback.AsNoTracking().Select(x => new ExportFeedbackDto(
            x.Id, x.LocationId, x.TouchpointId, x.Rating, x.Message, x.ContactEmail,
            x.ContactPhone, x.ContactConsent, x.ConsentTextVersion, x.Status, x.CreatedAtUtc,
            x.AnonymizedAtUtc)).ToListAsync(cancellationToken);
        var users = await (from membership in dbContext.TenantMemberships.AsNoTracking()
            join user in dbContext.Users.AsNoTracking() on membership.UserId equals user.Id
            select new ExportUserDto(membership.Id, membership.Role, membership.AllLocations,
                membership.IsActive, user.Id, user.Email!, user.DisplayName))
            .ToListAsync(cancellationToken);
        return new(businesses, locations, touchpoints, users, feedback);
    }

    public void AddExportAudit(Guid tenantId, Guid actorId, DateTimeOffset now) =>
        dbContext.AuditLogs.Add(new AuditLog(Guid.NewGuid(), tenantId, actorId,
            "TenantDataExported", "Tenant", tenantId.ToString(), now));
}
