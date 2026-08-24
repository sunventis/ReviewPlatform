namespace ReviewPlatform.Domain.Authorization;

public enum TenantRole
{
    TenantOwner = 1,
    Manager = 2,
    Staff = 3,
    Analyst = 4
}

public static class PlatformRoles
{
    public const string PlatformAdmin = "PlatformAdmin";
    public const string TenantOwner = "TenantOwner";
    public const string Manager = "Manager";
    public const string Staff = "Staff";
    public const string Analyst = "Analyst";

    public static readonly string[] All = [PlatformAdmin, TenantOwner, Manager, Staff, Analyst];
}
