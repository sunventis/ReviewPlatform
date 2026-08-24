using ReviewPlatform.Domain.Businesses;

namespace ReviewPlatform.UnitTests.Businesses;

public sealed class BusinessTests
{
    [Fact]
    public void Constructor_NormalizesBusinessIdentity()
    {
        var business = new Business(Guid.NewGuid(), Guid.NewGuid(), "  Brew Cafe  ", "  BREW-CAFE  ",
            DateTimeOffset.Parse("2026-08-22T10:00:00Z"));

        Assert.Equal("Brew Cafe", business.Name);
        Assert.Equal("brew-cafe", business.Slug);
        Assert.True(business.IsActive);
    }

    [Fact]
    public void Location_NormalizesOptionalSettings()
    {
        var location = new Location(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " Kadıköy ",
            " Place-123 ", " +905551112233 ", DateTimeOffset.UtcNow);

        Assert.Equal("Kadıköy", location.Name);
        Assert.Equal("Place-123", location.GooglePlaceId);
        Assert.Equal("+905551112233", location.WhatsappNumber);
    }
}
