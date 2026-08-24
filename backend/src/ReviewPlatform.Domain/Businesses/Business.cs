using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Businesses;

public sealed class Business : Entity, ITenantScopedEntity
{
    private Business() { }

    public Business(Guid id, Guid tenantId, string name, string slug, DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty || tenantId == Guid.Empty) throw new ArgumentException("Geçerli kimlik bilgileri zorunludur.");
        SetNameAndSlug(name, slug);
        Id = id;
        TenantId = tenantId;
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid TenantId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    public void Update(string name, string slug, DateTimeOffset now)
    {
        SetNameAndSlug(name, slug);
        UpdatedAtUtc = now;
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        UpdatedAtUtc = now;
    }

    private void SetNameAndSlug(string name, string slug)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("İşletme adı zorunludur.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("İşletme kodu zorunludur.", nameof(slug));
        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
    }
}
