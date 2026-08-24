using ReviewPlatform.Application.Abstractions.Environment;
using ReviewPlatform.Application.Abstractions.Links;
using ReviewPlatform.Application.Abstractions.Security;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Application.Abstractions.Time;
using ReviewPlatform.Application.Common;
using ReviewPlatform.Application.Messaging;
using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Memberships;

namespace ReviewPlatform.Application.Features.Users;

public sealed class ListUsersQueryHandler(IUserManagementRepository repository)
    : IRequestHandler<ListUsersQuery, IReadOnlyList<UserMembershipDto>>
{
    public Task<IReadOnlyList<UserMembershipDto>> Handle(ListUsersQuery request,
        CancellationToken cancellationToken) => repository.ListAsync(cancellationToken);
}

public sealed class CreateInvitationCommandHandler(IUserManagementRepository repository,
    IUserManagementIdentityGateway identity, ICurrentTenant tenant, IClock clock,
    ISecureTokenService tokens, IPublicAppLinkBuilder links, IApplicationEnvironment environment)
    : IRequestHandler<CreateInvitationCommand, Result<InvitationResponse>>
{
    public async Task<Result<InvitationResponse>> Handle(CreateInvitationCommand request,
        CancellationToken cancellationToken)
    {
        if (!tenant.Id.HasValue) return Forbidden("tenant.missing", "İşletme hesabı bilgisi bulunamadı.");
        var tenantId = tenant.Id.Value;
        if (!await repository.CanAddUserAsync(tenantId, cancellationToken))
            return Conflict("users.quota_exceeded", "Kullanıcı kotası aşıldı.");
        if (request.Role == TenantRole.TenantOwner)
            return Invalid("users.owner_invite", "İşletme sahibi rolüyle davet gönderilemez.");
        if (request.ActorIsManager && request.Role == TenantRole.Manager)
            return Forbidden("users.manager_forbidden", "Yöneticiler başka bir yönetici davet edemez.");

        var locationIds = request.AllLocations ? [] : request.LocationIds?.Distinct().ToArray() ?? [];
        if (!request.AllLocations && locationIds.Length == 0)
            return Invalid("users.location_required", "En az bir şube seçilmelidir.");
        if (!request.AllLocations && !await repository.AreLocationsValidAsync(locationIds, cancellationToken))
            return Invalid("users.locations_invalid", "Seçilen şubelerden biri veya birkaçı geçersizdir.");

        var email = request.Email.Trim().ToLowerInvariant();
        if (await identity.EmailExistsAsync(email, cancellationToken))
            return Conflict("users.email_exists", "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.");
        if (await repository.HasActiveInvitationAsync(email, clock.UtcNow, cancellationToken))
            return Conflict("users.invitation_exists", "Bu kullanıcı için aktif bir davet zaten var.");

        var rawToken = tokens.Generate();
        var invitation = new UserInvitation(Guid.NewGuid(), tenantId, email, tokens.Hash(rawToken),
            request.Role, request.AllLocations, request.ActorId, clock.UtcNow.AddHours(72), clock.UtcNow);
        repository.AddInvitation(invitation, locationIds);
        repository.QueueInvitationEmail(tenantId, invitation.Email, links.Invitation(rawToken), clock.UtcNow);
        var exposeToken = environment.ExposeOneTimeLinks;
        return Result<InvitationResponse>.Success(new(invitation.Id, invitation.Email, invitation.Role,
            invitation.ExpiresAtUtc, exposeToken ? rawToken : null, exposeToken
                ? "Development-only token. Deliver it through a trusted channel."
                : "Invitation created."));
    }

    private static Result<InvitationResponse> Invalid(string code, string message) =>
        Result<InvitationResponse>.Failure(new Error(code, message, ErrorType.Validation));
    private static Result<InvitationResponse> Forbidden(string code, string message) =>
        Result<InvitationResponse>.Failure(new Error(code, message, ErrorType.Forbidden));
    private static Result<InvitationResponse> Conflict(string code, string message) =>
        Result<InvitationResponse>.Failure(new Error(code, message, ErrorType.Conflict));
}

public sealed class AcceptInvitationCommandHandler(IUserManagementRepository repository,
    IUserManagementIdentityGateway identity, ITenantContextInitializer tenantInitializer,
    ISecureTokenService tokens, IClock clock)
    : IRequestHandler<AcceptInvitationCommand, Result<AcceptedUserResponse>>
{
    public async Task<Result<AcceptedUserResponse>> Handle(AcceptInvitationCommand request,
        CancellationToken cancellationToken)
    {
        var invitation = await repository.FindInvitationByTokenHashAsync(tokens.Hash(request.Token),
            cancellationToken);
        if (invitation is null || invitation.IsAccepted || invitation.ExpiresAtUtc <= clock.UtcNow)
            return InvalidInvitation();
        if (await identity.EmailExistsAsync(invitation.Email, cancellationToken))
            return Result<AcceptedUserResponse>.Failure(new Error("users.email_exists",
                "Bu e-posta adresiyle kayıtlı bir kullanıcı zaten var.", ErrorType.Conflict));

        var created = await identity.CreateInvitedUserAsync(invitation.Email, request.DisplayName.Trim(),
            request.Password, clock.UtcNow, cancellationToken);
        if (!created.Succeeded)
            return Result<AcceptedUserResponse>.Failure(new Error("users.creation_failed",
                "Kullanıcı hesabı oluşturulamadı.", ErrorType.Validation, created.Errors));

        tenantInitializer.Set(invitation.TenantId);
        var membership = new TenantMembership(Guid.NewGuid(), invitation.TenantId, created.UserId!.Value,
            invitation.Role, invitation.AllLocations, clock.UtcNow);
        var locationIds = await repository.GetInvitationLocationIdsAsync(invitation.Id, cancellationToken);
        repository.AddMembership(membership, locationIds);
        invitation.Accept(clock.UtcNow);
        return Result<AcceptedUserResponse>.Success(new(created.UserId.Value, invitation.Email,
            request.DisplayName.Trim()));
    }

    private static Result<AcceptedUserResponse> InvalidInvitation() =>
        Result<AcceptedUserResponse>.Failure(new Error("invitation.invalid",
            "Davet bağlantısı geçersiz veya süresi dolmuş.", ErrorType.Validation));
}

public sealed class UpdateMembershipCommandHandler(IUserManagementRepository repository, IClock clock)
    : IRequestHandler<UpdateMembershipCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(UpdateMembershipCommand request,
        CancellationToken cancellationToken)
    {
        var membership = await repository.FindMembershipAsync(request.MembershipId, true, cancellationToken);
        if (membership is null) return NotFound();
        if (membership.Role == TenantRole.TenantOwner || request.Role == TenantRole.TenantOwner)
            return Invalid("users.owner_immutable", "İşletme sahibinin yetkileri buradan değiştirilemez.");
        if (request.ActorIsManager && request.Role == TenantRole.Manager)
            return Result<bool>.Failure(new Error("users.manager_forbidden",
                "Yöneticiler yönetici rolü atayamaz.", ErrorType.Forbidden));
        var locationIds = request.AllLocations ? [] : request.LocationIds?.Distinct().ToArray() ?? [];
        if (!request.AllLocations && locationIds.Length == 0)
            return Invalid("users.location_required", "En az bir şube seçilmelidir.");
        if (!request.AllLocations && !await repository.AreLocationsValidAsync(locationIds, cancellationToken))
            return Invalid("users.locations_invalid", "Seçilen şubelerden biri veya birkaçı geçersizdir.");
        await repository.ReplaceLocationAccessAsync(membership, locationIds, cancellationToken);
        membership.ChangeRole(request.Role, request.AllLocations, clock.UtcNow);
        return Result<bool>.Success(true);
    }

    private static Result<bool> NotFound() => Result<bool>.Failure(new Error("users.membership_not_found",
        "Kullanıcı üyeliği bulunamadı.", ErrorType.NotFound));
    private static Result<bool> Invalid(string code, string message) =>
        Result<bool>.Failure(new Error(code, message, ErrorType.Validation));
}

public sealed class SetMembershipActiveCommandHandler(IUserManagementRepository repository,
    IUserManagementIdentityGateway identity, IClock clock)
    : IRequestHandler<SetMembershipActiveCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetMembershipActiveCommand request,
        CancellationToken cancellationToken)
    {
        var membership = await repository.FindMembershipAsync(request.MembershipId, true, cancellationToken);
        if (membership is null) return NotFound();
        if (membership.Role == TenantRole.TenantOwner)
            return Invalid("users.owner_deactivation", "İşletme sahibi buradan pasifleştirilemez.");
        if (membership.UserId == request.ActorId)
            return Invalid("users.self_deactivation", "Kendi hesabınızı pasifleştiremezsiniz.");
        if (await identity.UserExistsAsync(membership.UserId, cancellationToken))
        {
            var errors = await identity.RevokeSessionsAsync(membership.UserId, cancellationToken);
            if (errors.Count > 0) return Result<bool>.Failure(new Error("users.session_revoke_failed",
                "Aktif oturumlar sonlandırılamadı.", ErrorType.Validation, errors));
        }
        membership.SetActive(request.IsActive, clock.UtcNow);
        return Result<bool>.Success(true);
    }

    private static Result<bool> NotFound() => Result<bool>.Failure(new Error("users.membership_not_found",
        "Kullanıcı üyeliği bulunamadı.", ErrorType.NotFound));
    private static Result<bool> Invalid(string code, string message) =>
        Result<bool>.Failure(new Error(code, message, ErrorType.Validation));
}

public sealed class RevokeUserSessionsCommandHandler(IUserManagementRepository repository,
    IUserManagementIdentityGateway identity)
    : IRequestHandler<RevokeUserSessionsCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RevokeUserSessionsCommand request,
        CancellationToken cancellationToken)
    {
        var membership = await repository.FindMembershipAsync(request.MembershipId, false, cancellationToken);
        if (membership is null) return Result<bool>.Failure(new Error("users.membership_not_found",
            "Kullanıcı üyeliği bulunamadı.", ErrorType.NotFound));
        if (membership.UserId == request.ActorId)
            return Result<bool>.Failure(new Error("users.current_session",
                "Mevcut oturumunuzu sonlandırmak için çıkış yapın.", ErrorType.Validation));
        if (!await identity.UserExistsAsync(membership.UserId, cancellationToken))
            return Result<bool>.Failure(new Error("users.user_not_found", "Kullanıcı bulunamadı.",
                ErrorType.NotFound));
        var errors = await identity.RevokeSessionsAsync(membership.UserId, cancellationToken);
        return errors.Count == 0 ? Result<bool>.Success(true) : Result<bool>.Failure(new Error(
            "users.session_revoke_failed", "Aktif oturumlar sonlandırılamadı.",
            ErrorType.Validation, errors));
    }
}
