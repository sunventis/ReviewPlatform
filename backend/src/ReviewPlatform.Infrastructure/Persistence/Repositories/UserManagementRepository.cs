using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ReviewPlatform.Application.Features.Users;
using ReviewPlatform.Domain.Memberships;
using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Infrastructure.Operations;

namespace ReviewPlatform.Infrastructure.Persistence.Repositories;

internal sealed class UserManagementRepository(ApplicationDbContext dbContext)
    : IUserManagementRepository
{
    public async Task<IReadOnlyList<UserMembershipDto>> ListAsync(CancellationToken cancellationToken)
    {
        var memberships = await (from membership in dbContext.TenantMemberships.AsNoTracking()
            join user in dbContext.Users.AsNoTracking() on membership.UserId equals user.Id
            orderby user.DisplayName
            select new { membership, user.Email, user.DisplayName }).ToListAsync(cancellationToken);
        var access = await dbContext.UserLocationAccesses.AsNoTracking().ToListAsync(cancellationToken);
        return memberships.Select(x => new UserMembershipDto(x.membership.Id, x.membership.UserId,
            x.Email!, x.DisplayName, x.membership.Role, x.membership.AllLocations,
            x.membership.IsActive, x.membership.CreatedAtUtc, access
                .Where(a => a.MembershipId == x.membership.Id).Select(a => a.LocationId).ToArray())).ToArray();
    }

    public async Task<bool> CanAddUserAsync(Guid tenantId, CancellationToken cancellationToken) =>
        await dbContext.TenantMemberships.CountAsync(x => x.IsActive, cancellationToken) <
        await dbContext.TenantSubscriptions.AsNoTracking().Where(x => x.TenantId == tenantId)
            .Select(x => x.MaxUsers).SingleAsync(cancellationToken);

    public Task<bool> HasActiveInvitationAsync(string email, DateTimeOffset now,
        CancellationToken cancellationToken) => dbContext.UserInvitations.AnyAsync(x =>
            x.Email == email && !x.IsAccepted && x.ExpiresAtUtc > now, cancellationToken);

    public async Task<bool> AreLocationsValidAsync(IReadOnlyCollection<Guid> locationIds,
        CancellationToken cancellationToken) => await dbContext.Locations
        .CountAsync(x => locationIds.Contains(x.Id), cancellationToken) == locationIds.Count;

    public void AddInvitation(UserInvitation invitation, IReadOnlyCollection<Guid> locationIds)
    {
        dbContext.UserInvitations.Add(invitation);
        dbContext.InvitationLocationAccesses.AddRange(locationIds.Select(locationId =>
            new InvitationLocationAccess(invitation.TenantId, invitation.Id, locationId)));
    }

    public void QueueInvitationEmail(Guid tenantId, string recipient, string invitationUrl,
        DateTimeOffset now) => dbContext.OutboxMessages.Add(new OutboxMessage(Guid.NewGuid(), tenantId,
        "EmailNotification", JsonSerializer.Serialize(new OutboxWorker.EmailNotificationPayload(recipient,
            "NPlatform daveti", $"Hesabınızı 72 saat içinde oluşturun: {invitationUrl}")), now));

    public Task<UserInvitation?> FindInvitationByTokenHashAsync(string tokenHash,
        CancellationToken cancellationToken) => dbContext.UserInvitations.IgnoreQueryFilters()
        .SingleOrDefaultAsync(x => x.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetInvitationLocationIdsAsync(Guid invitationId,
        CancellationToken cancellationToken) => await dbContext.InvitationLocationAccesses
        .IgnoreQueryFilters().Where(x => x.InvitationId == invitationId).Select(x => x.LocationId)
        .ToListAsync(cancellationToken);

    public void AddMembership(TenantMembership membership, IReadOnlyCollection<Guid> locationIds)
    {
        dbContext.TenantMemberships.Add(membership);
        dbContext.UserLocationAccesses.AddRange(locationIds.Select(locationId =>
            new UserLocationAccess(membership.TenantId, membership.Id, locationId)));
    }

    public Task<TenantMembership?> FindMembershipAsync(Guid membershipId, bool tracking,
        CancellationToken cancellationToken)
    {
        var query = dbContext.TenantMemberships.AsQueryable();
        if (!tracking) query = query.AsNoTracking();
        return query.SingleOrDefaultAsync(x => x.Id == membershipId, cancellationToken);
    }

    public async Task ReplaceLocationAccessAsync(TenantMembership membership,
        IReadOnlyCollection<Guid> locationIds, CancellationToken cancellationToken)
    {
        var oldAccess = await dbContext.UserLocationAccesses
            .Where(x => x.MembershipId == membership.Id).ToListAsync(cancellationToken);
        dbContext.UserLocationAccesses.RemoveRange(oldAccess);
        dbContext.UserLocationAccesses.AddRange(locationIds.Select(locationId =>
            new UserLocationAccess(membership.TenantId, membership.Id, locationId)));
    }
}
