using ReviewPlatform.Domain.Common;

namespace ReviewPlatform.Domain.Tenants;

public sealed class Tenant : Entity
{
    private Tenant() { }

    public Tenant(Guid id, string name, string slug, DateTimeOffset createdAtUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("İşletme hesabı kimliği zorunludur.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("İşletme adı zorunludur.", nameof(name));
        if (string.IsNullOrWhiteSpace(slug)) throw new ArgumentException("İşletme kodu zorunludur.", nameof(slug));

        Id = id;
        Name = name.Trim();
        Slug = slug.Trim().ToLowerInvariant();
        IsActive = true;
        CreatedAtUtc = createdAtUtc;
    }

    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        UpdatedAtUtc = now;
    }
}
