using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Tests.ValueObjects;

public class ProgressiveDiscountTiersTests
{
    [Theory]
    [InlineData(3, 20)]
    [InlineData(2, 35)]
    [InlineData(1, 50)]
    [InlineData(0, 50)]
    public void Default_tiers_follow_RN_PRE_03(int daysRemaining, int expectedPercent)
        => Assert.Equal(expectedPercent, ProgressiveDiscountTiers.Default.DiscountFor(daysRemaining));

    [Theory]
    [InlineData(4)]
    [InlineData(10)]
    [InlineData(-1)]
    public void No_discount_outside_the_tiers(int daysRemaining)
        => Assert.Null(ProgressiveDiscountTiers.Default.DiscountFor(daysRemaining));

    [Fact]
    public void Custom_tiers_are_supported()
    {
        var tiers = new ProgressiveDiscountTiers([new DiscountTier(5, 10m), new DiscountTier(0, 60m)]);

        Assert.Equal(10m, tiers.DiscountFor(5));
        Assert.Equal(10m, tiers.DiscountFor(1));
        Assert.Equal(60m, tiers.DiscountFor(0));
    }

    [Fact]
    public void Discount_must_grow_as_expiration_approaches()
        => Assert.Throws<DomainException>(
            () => new ProgressiveDiscountTiers([new DiscountTier(3, 50m), new DiscountTier(1, 20m)]));

    [Fact]
    public void Duplicate_days_are_rejected()
        => Assert.Throws<DomainException>(
            () => new ProgressiveDiscountTiers([new DiscountTier(2, 20m), new DiscountTier(2, 30m)]));

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(-5)]
    public void Tier_percent_must_be_between_0_and_100(int percent)
        => Assert.Throws<DomainException>(() => new DiscountTier(1, percent));
}
