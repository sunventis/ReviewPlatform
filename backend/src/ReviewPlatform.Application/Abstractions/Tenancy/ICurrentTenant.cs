namespace ReviewPlatform.Application.Abstractions.Tenancy;

public interface ICurrentTenant
{
    Guid? Id { get; }
    bool IsAvailable { get; }
}

public interface ITenantContextInitializer
{
    void Set(Guid tenantId);
}
