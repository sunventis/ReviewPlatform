using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Configurations;

internal sealed class SurveyQrCodeConfiguration : IEntityTypeConfiguration<SurveyQrCode>
{
    public void Configure(EntityTypeBuilder<SurveyQrCode> builder)
    {
        builder.ToTable("SurveyQrCodes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsFixedLength().IsRequired();
        builder.Property(x => x.TokenPrefix).HasMaxLength(12).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.TouchpointId, x.IsActive });
        builder.HasOne<Touchpoint>().WithMany().HasForeignKey(x => x.TouchpointId).OnDelete(DeleteBehavior.Restrict);
    }
}
