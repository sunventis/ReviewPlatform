using ReviewPlatform.Application.Abstractions.Tenancy;

namespace ReviewPlatform.Infrastructure.Tenancy;

internal sealed class CurrentTenant : ICurrentTenant, ITenantContextInitializer
{
    public Guid? Id { get; private set; }
    public bool IsAvailable => Id.HasValue;

    public void Set(Guid tenantId)
    {
        if (tenantId == Guid.Empty) throw new ArgumentException("Tenant id cannot be empty.", nameof(tenantId));
        if (Id.HasValue && Id.Value != tenantId) throw new InvalidOperationException("Tenant cannot change during a request.");
        Id = tenantId;
    }
}
