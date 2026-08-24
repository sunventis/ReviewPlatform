using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.QrCodes.Create;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class CreateQrCodeRepository(ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ICreateQrCodeRepository
{
    public Task<QrTouchpoint?> FindActiveTouchpointAsync(Guid touchpointId,
        CancellationToken cancellationToken) => dbContext.Touchpoints.AsNoTracking()
        .Where(x => x.Id == touchpointId && x.IsActive)
        .Select(x => new QrTouchpoint(x.Id, x.LocationId))
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<bool> CanCurrentUserAccessLocationAsync(Guid locationId,
        CancellationToken cancellationToken)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        var userIdValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdValue, out var userId)) return false;
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.IsActive, cancellationToken);
        if (membership is null) return false;
        if (membership.Role == TenantRole.TenantOwner || membership.AllLocations) return true;
        return await dbContext.UserLocationAccesses.AsNoTracking()
            .AnyAsync(x => x.MembershipId == membership.Id && x.LocationId == locationId,
                cancellationToken);
    }

    public async Task RevokeActiveAsync(Guid touchpointId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var activeCodes = await dbContext.SurveyQrCodes
            .Where(x => x.TouchpointId == touchpointId && x.IsActive)
            .ToListAsync(cancellationToken);
        foreach (var activeCode in activeCodes) activeCode.Revoke(now);
    }

    public void Add(SurveyQrCode qrCode) => dbContext.SurveyQrCodes.Add(qrCode);
}
