using Microsoft.AspNetCore.Identity;
using ReviewPlatform.Application.Features.Tenants.Create;

namespace ReviewPlatform.Infrastructure.Identity;

internal sealed class UserAccountProvisioner(UserManager<ApplicationUser> userManager)
    : IUserAccountProvisioner
{
    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        await userManager.FindByEmailAsync(email) is not null;

    public async Task<AccountProvisionResult> CreateAsync(string email, string displayName,
        string bootstrapPassword, DateTimeOffset createdAtUtc, CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), Email = email, UserName = email, DisplayName = displayName,
            EmailConfirmed = true, CreatedAtUtc = createdAtUtc
        };
        var result = await userManager.CreateAsync(user, bootstrapPassword);
        return result.Succeeded
            ? new AccountProvisionResult(user.Id, new Dictionary<string, string[]>())
            : new AccountProvisionResult(null, result.Errors.GroupBy(x => x.Code)
                .ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray()));
    }

    public async Task<string> GeneratePasswordResetTokenAsync(Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Provisioned owner account was not found.");
        return await userManager.GeneratePasswordResetTokenAsync(user);
    }

    public async Task<string?> FindEmailAsync(Guid userId, CancellationToken cancellationToken) =>
        (await userManager.FindByIdAsync(userId.ToString()))?.Email;
}
