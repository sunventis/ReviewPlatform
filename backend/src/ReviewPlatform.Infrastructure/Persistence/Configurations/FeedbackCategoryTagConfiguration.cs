using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReviewPlatform.Domain.Feedback;

namespace ReviewPlatform.Infrastructure.Persistence.Configurations;

internal sealed class FeedbackCategoryTagConfiguration : IEntityTypeConfiguration<FeedbackCategoryTag>
{
    public void Configure(EntityTypeBuilder<FeedbackCategoryTag> builder)
    {
        builder.ToTable("FeedbackCategoryTags");
        builder.HasKey(x => new { x.FeedbackId, x.Category });
        builder.Property(x => x.Category).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(x => new { x.TenantId, x.Category });
        builder.HasOne<CustomerFeedback>().WithMany().HasForeignKey(x => x.FeedbackId).OnDelete(DeleteBehavior.Cascade);
    }
}
