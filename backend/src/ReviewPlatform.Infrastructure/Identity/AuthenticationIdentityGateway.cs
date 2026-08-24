using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using ReviewPlatform.Application.Features.Authentication;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Infrastructure.Identity;

internal sealed class AuthenticationIdentityGateway(UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : IAuthenticationIdentityGateway
{
    public async Task<AuthenticationUser?> FindByEmailAsync(string email,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? null : new(user.Id, user.Email!, user.DisplayName, user.IsActive,
            user.EmailConfirmed);
    }

    public async Task<bool> CheckPasswordAsync(Guid userId, string password,
        CancellationToken cancellationToken)
    {
        var user = await FindRequiredAsync(userId);
        return (await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded;
    }

    public async Task<bool> IsPlatformAdminAsync(Guid userId, CancellationToken cancellationToken) =>
        await userManager.IsInRoleAsync(await FindRequiredAsync(userId), PlatformRoles.PlatformAdmin);

    public async Task SignInPlatformAsync(Guid userId, bool persistent, CancellationToken cancellationToken) =>
        await signInManager.SignInAsync(await FindRequiredAsync(userId), persistent);

    public async Task SignInTenantAsync(Guid userId, Guid tenantId, TenantRole role, bool persistent,
        CancellationToken cancellationToken) => await signInManager.SignInWithClaimsAsync(
        await FindRequiredAsync(userId), persistent,
        [new Claim(CustomClaimTypes.TenantId, tenantId.ToString()), new Claim(ClaimTypes.Role, role.ToString())]);

    public Task SignOutAsync(CancellationToken cancellationToken) => signInManager.SignOutAsync();

    public async Task<string> GeneratePasswordResetTokenAsync(Guid userId,
        CancellationToken cancellationToken) =>
        await userManager.GeneratePasswordResetTokenAsync(await FindRequiredAsync(userId));

    public async Task<IdentityActionResult> ResetPasswordAsync(Guid userId, string token,
        string newPassword, CancellationToken cancellationToken)
    {
        var user = await FindRequiredAsync(userId);
        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded) await userManager.UpdateSecurityStampAsync(user);
        return ToResult(result);
    }

    public async Task<string> GenerateEmailConfirmationTokenAsync(Guid userId,
        CancellationToken cancellationToken) =>
        await userManager.GenerateEmailConfirmationTokenAsync(await FindRequiredAsync(userId));

    public async Task<IdentityActionResult> ConfirmEmailAsync(Guid userId, string token,
        CancellationToken cancellationToken) =>
        ToResult(await userManager.ConfirmEmailAsync(await FindRequiredAsync(userId), token));

    private async Task<ApplicationUser> FindRequiredAsync(Guid id) =>
        await userManager.FindByIdAsync(id.ToString())
        ?? throw new InvalidOperationException("Identity user was not found.");

    private static IdentityActionResult ToResult(IdentityResult result) => result.Succeeded
        ? IdentityActionResult.Success
        : new(result.Errors.GroupBy(x => x.Code)
            .ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
}
