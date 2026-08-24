using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Locations;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class LocationRepository(ApplicationDbContext dbContext,
    IHttpContextAccessor httpContextAccessor) : ILocationRepository
{
    private Guid CurrentUserId => Guid.Parse(httpContextAccessor.HttpContext!.User
        .FindFirstValue(ClaimTypes.NameIdentifier)!);

    public async Task<IReadOnlyList<LocationDto>> ListForCurrentUserAsync(CancellationToken cancellationToken)
    {
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleAsync(x => x.UserId == CurrentUserId, cancellationToken);
        var query = dbContext.Locations.AsNoTracking();
        if (membership.Role != TenantRole.TenantOwner && !membership.AllLocations)
        {
            var allowedIds = dbContext.UserLocationAccesses.Where(x => x.MembershipId == membership.Id)
                .Select(x => x.LocationId);
            query = query.Where(x => allowedIds.Contains(x.Id));
        }
        return await query.OrderBy(x => x.Name).Select(x => new LocationDto(x.Id, x.BusinessId,
            x.Name, x.GooglePlaceId, x.WhatsappNumber, x.IsActive)).ToListAsync(cancellationToken);
    }

    public async Task<bool> HasCapacityAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await dbContext.Locations.CountAsync(cancellationToken) < await dbContext.TenantSubscriptions
            .AsNoTracking().Where(x => x.TenantId == tenantId).Select(x => x.MaxLocations)
            .SingleAsync(cancellationToken);

    public async Task<bool> CurrentUserCanManageAllAsync(CancellationToken cancellationToken)
    {
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleAsync(x => x.UserId == CurrentUserId, cancellationToken);
        return membership.Role == TenantRole.TenantOwner || membership.AllLocations;
    }

    public async Task<bool> CurrentUserCanAccessAsync(Guid locationId, CancellationToken cancellationToken)
    {
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .SingleAsync(x => x.UserId == CurrentUserId, cancellationToken);
        return membership.Role == TenantRole.TenantOwner || membership.AllLocations ||
            await dbContext.UserLocationAccesses.AnyAsync(x => x.MembershipId == membership.Id &&
                x.LocationId == locationId, cancellationToken);
    }

    public Task<bool> BusinessExistsAsync(Guid businessId, CancellationToken cancellationToken) =>
        dbContext.Businesses.AnyAsync(x => x.Id == businessId, cancellationToken);
    public Task<Location?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Locations.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    public void Add(Location location) => dbContext.Locations.Add(location);
}
