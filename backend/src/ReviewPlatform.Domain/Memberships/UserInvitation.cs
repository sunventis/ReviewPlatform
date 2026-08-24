using ReviewPlatform.Domain.Authorization;
using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Memberships;

public sealed class UserInvitation : Entity, ITenantScopedEntity
{
    private UserInvitation() { }

    public UserInvitation(Guid id, Guid tenantId, string email, string tokenHash, TenantRole role,
        bool allLocations, Guid invitedByUserId, DateTimeOffset expiresAtUtc, DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("E-posta ve güvenli davet kodu zorunludur.");
        Id = id;
        TenantId = tenantId;
        Email = email.Trim().ToLowerInvariant();
        TokenHash = tokenHash;
        Role = role;
        AllLocations = allLocations;
        InvitedByUserId = invitedByUserId;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public TenantRole Role { get; private set; }
    public bool AllLocations { get; private set; }
    public Guid InvitedByUserId { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? AcceptedAtUtc { get; private set; }
    public bool IsAccepted => AcceptedAtUtc.HasValue;

    public void Accept(DateTimeOffset now)
    {
        if (IsAccepted) throw new InvalidOperationException("Davet daha önce kabul edilmiş.");
        if (ExpiresAtUtc <= now) throw new InvalidOperationException("Davetin süresi dolmuş.");
        AcceptedAtUtc = now;
        UpdatedAtUtc = now;
    }
}
