using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.QrCodes.Manage;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class QrCodeManagementRepository(ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : IQrCodeManagementRepository
{
    private Guid CurrentUserId => Guid.Parse(httpContextAccessor.HttpContext!.User
        .FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IReadOnlyList<QrCodeDto>> ListForCurrentUserAsync(Guid? touchpointId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.SurveyQrCodes.AsNoTracking();
        if (touchpointId.HasValue) query = query.Where(x => x.TouchpointId == touchpointId.Value);
        else
        {
            var membership = await dbContext.TenantMemberships.AsNoTracking()
                .SingleAsync(x => x.UserId == CurrentUserId, cancellationToken);
            if (membership.Role != TenantRole.TenantOwner && !membership.AllLocations)
            {
                var allowedLocationIds = dbContext.UserLocationAccesses
                    .Where(x => x.MembershipId == membership.Id).Select(x => x.LocationId);
                var allowedTouchpointIds = dbContext.Touchpoints
                    .Where(x => allowedLocationIds.Contains(x.LocationId)).Select(x => x.Id);
                query = query.Where(x => allowedTouchpointIds.Contains(x.TouchpointId));
            }
        }
        return await query.OrderByDescending(x => x.CreatedAtUtc).Select(x => new QrCodeDto(x.Id,
            x.TouchpointId, x.TokenPrefix, x.IsActive, x.ExpiresAtUtc, x.RevokedAtUtc, x.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public Task<Guid?> FindTouchpointLocationAsync(Guid touchpointId,
        CancellationToken cancellationToken) => dbContext.Touchpoints.Where(x => x.Id == touchpointId)
        .Select(x => (Guid?)x.LocationId).SingleOrDefaultAsync(cancellationToken);

    public async Task<(SurveyQrCode QrCode, Guid LocationId)?> FindWithLocationAsync(Guid id,
        CancellationToken cancellationToken)
    {
        var qrCode = await dbContext.SurveyQrCodes.SingleOrDefaultAsync(x => x.Id == id,
            cancellationToken);
        if (qrCode is null) return null;
        var locationId = await dbContext.Touchpoints.Where(x => x.Id == qrCode.TouchpointId)
            .Select(x => x.LocationId).SingleAsync(cancellationToken);
        return (qrCode, locationId);
    }
}
