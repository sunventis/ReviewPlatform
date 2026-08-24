using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Businesses;

public sealed class Location : Entity, ITenantScopedEntity
{
    private Location() { }

    public Location(Guid id, Guid tenantId, Guid businessId, string name, string? googlePlaceId,
        string? whatsappNumber, DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty || businessId == Guid.Empty)
            throw new ArgumentException("Geçerli kimlik bilgileri zorunludur.");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Şube adı zorunludur.", nameof(name));

        Id = id;
        TenantId = tenantId;
        BusinessId = businessId;
        Name = name.Trim();
        GooglePlaceId = NormalizeOptional(googlePlaceId);
        WhatsappNumber = NormalizeOptional(whatsappNumber);
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public Guid BusinessId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? GooglePlaceId { get; private set; }
    public string? WhatsappNumber { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string? googlePlaceId, string? whatsappNumber, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Şube adı zorunludur.", nameof(name));
        Name = name.Trim();
        GooglePlaceId = NormalizeOptional(googlePlaceId);
        WhatsappNumber = NormalizeOptional(whatsappNumber);
        UpdatedAtUtc = now;
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        UpdatedAtUtc = now;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
