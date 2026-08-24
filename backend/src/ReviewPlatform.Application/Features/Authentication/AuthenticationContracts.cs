using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Application.Features.Authentication;

public sealed record AuthenticationUser(Guid Id, string Email, string DisplayName,
    bool IsActive, bool EmailConfirmed);
public sealed record AuthenticationTenant(Guid Id, string Name, string Slug, bool SubscriptionActive);
public sealed record AuthenticationMembership(TenantRole Role);
public sealed record LoginResponse(Guid Id, string Email, string DisplayName, string Role,
    LoginTenantResponse? Tenant = null);
public sealed record LoginTenantResponse(Guid Id, string Name, string Slug);

public sealed record IdentityActionResult(IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => Errors.Count == 0;
    public static IdentityActionResult Success { get; } = new(new Dictionary<string, string[]>());
}

public interface IAuthenticationIdentityGateway
{
    Task<AuthenticationUser?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken);
    Task<bool> IsPlatformAdminAsync(Guid userId, CancellationToken cancellationToken);
    Task SignInPlatformAsync(Guid userId, bool persistent, CancellationToken cancellationToken);
    Task SignInTenantAsync(Guid userId, Guid tenantId, TenantRole role, bool persistent,
        CancellationToken cancellationToken);
    Task SignOutAsync(CancellationToken cancellationToken);
    Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken);
    Task<IdentityActionResult> ResetPasswordAsync(Guid userId, string token, string newPassword,
        CancellationToken cancellationToken);
    Task<string> GenerateEmailConfirmationTokenAsync(Guid userId, CancellationToken cancellationToken);
    Task<IdentityActionResult> ConfirmEmailAsync(Guid userId, string token,
        CancellationToken cancellationToken);
}

public interface IAuthenticationRepository
{
    Task<AuthenticationTenant?> FindTenantAsync(string slug, CancellationToken cancellationToken);
    Task<AuthenticationMembership?> FindMembershipAsync(Guid tenantId, Guid userId,
        CancellationToken cancellationToken);
    void QueueEmail(Guid tenantId, string recipient, string subject, string body, DateTimeOffset now);
}
