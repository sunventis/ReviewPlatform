using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReviewPlatform.Domain.Businesses;
using ReviewPlatform.Domain.Feedback;
using ReviewPlatform.Domain.Surveys;

namespace ReviewPlatform.Infrastructure.Persistence.Configurations;

internal sealed class ReviewLinkClickConfiguration : IEntityTypeConfiguration<ReviewLinkClick>
{
    public void Configure(EntityTypeBuilder<ReviewLinkClick> builder)
    {
        builder.ToTable("ReviewLinkClicks");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => x.SessionId).IsUnique();
        builder.HasIndex(x => new { x.TenantId, x.LocationId, x.CreatedAtUtc });
        builder.HasOne<SurveySession>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId).OnDelete(DeleteBehavior.Restrict);
    }
}
