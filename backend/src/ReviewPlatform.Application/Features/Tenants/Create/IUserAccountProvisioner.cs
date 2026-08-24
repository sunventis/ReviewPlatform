namespace ReviewPlatform.Application.Features.Tenants.Create;

public interface IUserAccountProvisioner
{
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);
    Task<AccountProvisionResult> CreateAsync(string email, string displayName, string bootstrapPassword,
        DateTimeOffset createdAtUtc, CancellationToken cancellationToken);
    Task<string> GeneratePasswordResetTokenAsync(Guid userId, CancellationToken cancellationToken);
    Task<string?> FindEmailAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed record AccountProvisionResult(Guid? UserId,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool Succeeded => UserId.HasValue;
}
