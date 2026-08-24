using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using ReviewPlatform.Application.Features.Platform;
using ReviewPlatform.Domain.Authorization;

namespace ReviewPlatform.Infrastructure.Identity;

internal sealed class PlatformBootstrapGateway(IConfiguration configuration,
    UserManager<ApplicationUser> userManager, RoleManager<IdentityRole<Guid>> roleManager)
    : IPlatformBootstrapGateway
{
    public bool IsKeyValid(string suppliedKey)
    {
        var expectedKey = configuration["Bootstrap:Key"];
        if (string.IsNullOrWhiteSpace(expectedKey) || string.IsNullOrWhiteSpace(suppliedKey)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expectedKey),
            Encoding.UTF8.GetBytes(suppliedKey));
    }

    public async Task<bool> AdminExistsAsync(CancellationToken cancellationToken) =>
        (await userManager.GetUsersInRoleAsync(PlatformRoles.PlatformAdmin)).Count > 0;

    public async Task<BootstrapCreationResult> CreateAdminAsync(string email, string displayName,
        string password, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!await roleManager.RoleExistsAsync(PlatformRoles.PlatformAdmin))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole<Guid>(PlatformRoles.PlatformAdmin));
            if (!roleResult.Succeeded) return Failed(roleResult);
        }
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(), Email = email, UserName = email, DisplayName = displayName,
            EmailConfirmed = true, CreatedAtUtc = now
        };
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded) return Failed(created);
        var assigned = await userManager.AddToRoleAsync(user, PlatformRoles.PlatformAdmin);
        return assigned.Succeeded ? new(user.Id, new Dictionary<string, string[]>()) : Failed(assigned);
    }

    private static BootstrapCreationResult Failed(IdentityResult result) => new(null,
        result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key,
            x => x.Select(e => e.Description).ToArray()));
}
