using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReviewPlatform.Domain.Businesses;
using ReviewPlatform.Domain.Memberships;

namespace ReviewPlatform.Infrastructure.Persistence.Configurations;

internal sealed class UserLocationAccessConfiguration : IEntityTypeConfiguration<UserLocationAccess>
{
    public void Configure(EntityTypeBuilder<UserLocationAccess> builder)
    {
        builder.ToTable("UserLocationAccesses");
        builder.HasKey(x => new { x.MembershipId, x.LocationId });
        builder.HasIndex(x => new { x.TenantId, x.LocationId });
        builder.HasOne<TenantMembership>().WithMany().HasForeignKey(x => x.MembershipId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
    }
}
