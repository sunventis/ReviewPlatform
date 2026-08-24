using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Touchpoints;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class TouchpointRepository(ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ITouchpointRepository
{
    private Guid CurrentUserId => Guid.Parse(httpContextAccessor.HttpContext!.User
        .FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IReadOnlyList<TouchpointDto>> ListForCurrentUserAsync(Guid? locationId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Touchpoints.AsNoTracking();
        if (locationId.HasValue) query = query.Where(x => x.LocationId == locationId.Value);
        else
        {
            var membership = await MembershipAsync(cancellationToken);
            if (membership.Role != TenantRole.TenantOwner && !membership.AllLocations)
            {
                var allowedLocationIds = dbContext.UserLocationAccesses
                    .Where(x => x.MembershipId == membership.Id).Select(x => x.LocationId);
                query = query.Where(x => allowedLocationIds.Contains(x.LocationId));
            }
        }
        return await query.OrderBy(x => x.Name).Select(x => new TouchpointDto(x.Id, x.LocationId,
            x.Name, x.Code, x.Type, x.IsActive, x.CreatedAtUtc)).ToListAsync(cancellationToken);
    }

    public async Task<bool> HasCapacityAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await dbContext.Touchpoints.CountAsync(x => x.IsActive, cancellationToken) <
        await dbContext.TenantSubscriptions.AsNoTracking().Where(x => x.TenantId == tenantId)
            .Select(x => x.MaxTouchpoints).SingleAsync(cancellationToken);

    public async Task<bool> CurrentUserCanAccessAsync(Guid locationId, CancellationToken cancellationToken)
    {
        var membership = await MembershipAsync(cancellationToken);
        return membership.Role == TenantRole.TenantOwner || membership.AllLocations ||
            await dbContext.UserLocationAccesses.AnyAsync(x => x.MembershipId == membership.Id &&
                x.LocationId == locationId, cancellationToken);
    }

    public Task<bool> LocationExistsAsync(Guid locationId, CancellationToken cancellationToken) =>
        dbContext.Locations.AnyAsync(x => x.Id == locationId, cancellationToken);
    public Task<bool> CodeExistsAsync(Guid locationId, string code, Guid? exceptId,
        CancellationToken cancellationToken) => dbContext.Touchpoints.AnyAsync(x =>
        x.LocationId == locationId && x.Code == code && (!exceptId.HasValue || x.Id != exceptId.Value),
        cancellationToken);
    public Task<Touchpoint?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Touchpoints.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    public void Add(Touchpoint touchpoint) => dbContext.Touchpoints.Add(touchpoint);

    private Task<ReviewPlatform.Domain.Memberships.TenantMembership> MembershipAsync(
        CancellationToken cancellationToken) => dbContext.TenantMemberships.AsNoTracking()
        .SingleAsync(x => x.UserId == CurrentUserId, cancellationToken);
}
