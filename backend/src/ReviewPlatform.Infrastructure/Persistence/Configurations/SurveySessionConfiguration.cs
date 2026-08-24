using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReviewPlatform.Domain.Businesses;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Configurations;

internal sealed class SurveySessionConfiguration : IEntityTypeConfiguration<SurveySession>
{
    public void Configure(EntityTypeBuilder<SurveySession> builder)
    {
        builder.ToTable("SurveySessions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AccessTokenHash).HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(x => x.DeviceIdentifierHash).HasMaxLength(64).IsFixedLength();
        builder.Property(x => x.IpAddressHash).HasMaxLength(64).IsFixedLength();
        builder.HasIndex(x => x.AccessTokenHash).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.TouchpointId, x.DeviceIdentifierHash, x.CompletedAtUtc });
        builder.HasIndex(x => new { x.LocationId, x.DeviceIdentifierHash, x.CompletedAtUtc });
        builder.HasIndex(x => new { x.LocationId, x.IpAddressHash, x.CompletedAtUtc });
        builder.HasOne<SurveyQrCode>().WithMany().HasForeignKey(x => x.QrCodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Touchpoint>().WithMany().HasForeignKey(x => x.TouchpointId).OnDelete(DeleteBehavior.Restrict);
    }
}
