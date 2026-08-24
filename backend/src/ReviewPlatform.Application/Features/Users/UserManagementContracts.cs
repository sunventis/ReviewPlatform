using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Memberships;

namespace ReviewPlatform.Application.Features.Users;

public sealed record UserMembershipDto(Guid Id, Guid UserId, string Email, string DisplayName,
    TenantRole Role, bool AllLocations, bool IsActive, DateTimeOffset CreatedAtUtc,
    IReadOnlyCollection<Guid> LocationIds);

public sealed record InvitationResponse(Guid Id, string Email, TenantRole Role,
    DateTimeOffset ExpiresAtUtc, string? InvitationToken, string Note);

public sealed record AcceptedUserResponse(Guid Id, string Email, string DisplayName);

public sealed record UserIdentityCreationResult(Guid? UserId,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => UserId.HasValue;
}

public interface IUserManagementIdentityGateway
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);
    Task<UserIdentityCreationResult> CreateInvitedUserAsync(string email, string displayName,
        string password, DateTimeOffset now, CancellationToken cancellationToken);
    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<string, string[]>> RevokeSessionsAsync(Guid userId,
        CancellationToken cancellationToken);
}

public interface IUserManagementRepository
{
    Task<IReadOnlyList<UserMembershipDto>> ListAsync(CancellationToken cancellationToken);
    Task<bool> CanAddUserAsync(Guid tenantId, CancellationToken cancellationToken);
    Task<bool> HasActiveInvitationAsync(string email, DateTimeOffset now,
        CancellationToken cancellationToken);
    Task<bool> AreLocationsValidAsync(IReadOnlyCollection<Guid> locationIds,
        CancellationToken cancellationToken);
    void AddInvitation(UserInvitation invitation, IReadOnlyCollection<Guid> locationIds);
    void QueueInvitationEmail(Guid tenantId, string recipient, string invitationUrl,
        DateTimeOffset now);
    Task<UserInvitation?> FindInvitationByTokenHashAsync(string tokenHash,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> GetInvitationLocationIdsAsync(Guid invitationId,
        CancellationToken cancellationToken);
    void AddMembership(TenantMembership membership, IReadOnlyCollection<Guid> locationIds);
    Task<TenantMembership?> FindMembershipAsync(Guid membershipId, bool tracking,
        CancellationToken cancellationToken);
    Task ReplaceLocationAccessAsync(TenantMembership membership,
        IReadOnlyCollection<Guid> locationIds, CancellationToken cancellationToken);
}
