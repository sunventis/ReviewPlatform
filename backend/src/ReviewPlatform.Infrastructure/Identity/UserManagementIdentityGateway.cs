using Microsoft.AspNetCore.Identity;
using ReviewPlatform.Application.Features.Users;

namespace ReviewPlatform.Infrastructure.Identity;

internal sealed class UserManagementIdentityGateway(UserManager<ApplicationUser> userManager)
    : IUserManagementIdentityGateway
{
    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        await userManager.FindByEmailAsync(email) is not null;

    public async Task<UserIdentityCreationResult> CreateInvitedUserAsync(string email,
        string displayName, string password, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), Email = email, UserName = email, DisplayName = displayName,
            EmailConfirmed = true, CreatedAtUtc = now
        };
        var result = await userManager.CreateAsync(user, password);
        return result.Succeeded
            ? new(user.Id, new Dictionary<string, string[]>())
            : new(null, result.Errors.GroupBy(x => x.Code)
                .ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
    }

    public async Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken) =>
        await userManager.FindByIdAsync(userId.ToString()) is not null;

    public async Task<IReadOnlyDictionary<string, string[]>> RevokeSessionsAsync(Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return new Dictionary<string, string[]> { ["UserNotFound"] = ["Kullanıcı bulunamadı."] };
        var result = await userManager.UpdateSecurityStampAsync(user);
        return result.Succeeded ? new Dictionary<string, string[]>() : result.Errors
            .GroupBy(x => x.Code).ToDictionary(x => x.Key,
                x => x.Select(e => e.Description).ToArray());
    }
}
