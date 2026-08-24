using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using ReviewPlatform.Application.Abstractions.Tenancy;
using ReviewPlatform.Domain.Auditing;
using ReviewPlatform.Domain.Businesses;
using ReviewPlatform.Domain.Common;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Memberships;
using ReviewPlatform.Domain.Operations;
using ReviewPlatform.Domain.Surveys;
using ReviewPlatform.Domain.Tenants;
using ReviewPlatform.Domain.Subscriptions;
using ReviewPlatform.Infrastructure.Identity;

namespace ReviewPlatform.Infrastructure.Persistence;

public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ICurrentTenant currentTenant,
    IHttpContextAccessor httpContextAccessor)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<TenantMembership> TenantMemberships => Set<TenantMembership>();
    public DbSet<UserLocationAccess> UserLocationAccesses => Set<UserLocationAccess>();
    public DbSet<UserInvitation> UserInvitations => Set<UserInvitation>();
    public DbSet<InvitationLocationAccess> InvitationLocationAccesses => Set<InvitationLocationAccess>();
    public DbSet<Touchpoint> Touchpoints => Set<Touchpoint>();
    public DbSet<SurveyQrCode> SurveyQrCodes => Set<SurveyQrCode>();
    public DbSet<SurveySession> SurveySessions => Set<SurveySession>();
    public DbSet<CustomerFeedback> Feedback => Set<CustomerFeedback>();
    public DbSet<FeedbackCategoryTag> FeedbackCategoryTags => Set<FeedbackCategoryTag>();
    public DbSet<FeedbackNote> FeedbackNotes => Set<FeedbackNote>();
    public DbSet<ReviewLinkClick> ReviewLinkClicks => Set<ReviewLinkClick>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<TenantSubscription> TenantSubscriptions => Set<TenantSubscription>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        builder.Entity<AuditLog>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<Business>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<Location>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<TenantMembership>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<UserLocationAccess>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<UserInvitation>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<InvitationLocationAccess>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<Touchpoint>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<SurveyQrCode>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<SurveySession>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<CustomerFeedback>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<FeedbackCategoryTag>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<FeedbackNote>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<ReviewLinkClick>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
        builder.Entity<OutboxMessage>()
            .HasQueryFilter(item => currentTenant.Id.HasValue && item.TenantId == currentTenant.Id.Value);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ValidateTenantBoundaries();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ValidateTenantBoundaries();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ValidateTenantBoundaries()
    {
        AddAuditEntries();
        var tenantEntries = ChangeTracker.Entries<ITenantScopedEntity>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted);

        foreach (var entry in tenantEntries)
        {
            if (!currentTenant.Id.HasValue)
                throw new InvalidOperationException("A tenant context is required for tenant-scoped writes.");

            if (entry.Entity.TenantId != currentTenant.Id.Value)
                throw new InvalidOperationException("Cross-tenant writes are not allowed.");
        }
    }

    private void AddAuditEntries()
    {
        if (!currentTenant.Id.HasValue) return;
        var now = DateTimeOffset.UtcNow;
        var context = httpContextAccessor.HttpContext;
        var userIdText = context?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = Guid.TryParse(userIdText, out var parsedUserId) ? parsedUserId : (Guid?)null;
        var candidates = ChangeTracker.Entries<Entity>()
            .Where(x => x.Entity is ITenantScopedEntity and not AuditLog and not OutboxMessage &&
                        x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToArray();
        foreach (var entry in candidates)
        {
            var changes = entry.Properties.Where(x => entry.State != EntityState.Modified || x.IsModified)
                .Where(x => !x.Metadata.IsPrimaryKey())
                .ToDictionary(x => x.Metadata.Name, x => IsSensitive(x.Metadata.Name)
                    ? (object?)"[REDACTED]"
                    : entry.State == EntityState.Deleted ? x.OriginalValue : x.CurrentValue);
            AuditLogs.Add(new AuditLog(Guid.NewGuid(), currentTenant.Id.Value, userId, entry.State.ToString(),
                entry.Metadata.ClrType.Name, entry.Entity.Id.ToString(), now, JsonSerializer.Serialize(changes),
                context?.TraceIdentifier, context?.Connection.RemoteIpAddress?.ToString()));
        }
    }

    private static bool IsSensitive(string propertyName) => propertyName.Contains("Password", StringComparison.OrdinalIgnoreCase) ||
        propertyName.Contains("Token", StringComparison.OrdinalIgnoreCase) ||
        propertyName is "ContactEmail" or "ContactPhone" or "SecurityStamp" or "ConcurrencyStamp";
}
