using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReviewPlatform.Domain.Businesses;
using ReviewPlatform.Domain.Memberships;

namespace ReviewPlatform.Infrastructure.Persistence.Configurations;

internal sealed class InvitationLocationAccessConfiguration : IEntityTypeConfiguration<InvitationLocationAccess>
{
    public void Configure(EntityTypeBuilder<InvitationLocationAccess> builder)
    {
        builder.ToTable("InvitationLocationAccesses");
        builder.HasKey(x => new { x.InvitationId, x.LocationId });
        builder.HasIndex(x => new { x.TenantId, x.LocationId });
        builder.HasOne<UserInvitation>().WithMany().HasForeignKey(x => x.InvitationId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
    }
}
