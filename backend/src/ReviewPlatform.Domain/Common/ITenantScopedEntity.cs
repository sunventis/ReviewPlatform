namespace ReviewPlatform.Domain.Common;

public interface ITenantScopedEntity
{
    Guid TenantId { get; }
}
