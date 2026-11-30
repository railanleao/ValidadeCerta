using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class ProductTests
{
    private static readonly ProgressiveDiscountTiers Tiers = ProgressiveDiscountTiers.Default;

    [Fact]
    public void New_product_is_active_with_offer_price()
    {
        var product = Product(originalPrice: 10m, offerPrice: 9m, quantity: 4);

        Assert.Equal(ProductStatus.Active, product.Status);
        Assert.Equal(9m, product.CurrentPrice);
        Assert.Equal(4, product.AvailableQuantity);
        Assert.False(product.ProgressiveDiscountEnabled);
    }

    [Fact]
    public void Expired_product_cannot_be_published()
        => Assert.Throws<DomainException>(() => Product(daysToExpire: -1));

    [Fact]
    public void Product_expiring_today_can_be_published()
        => Assert.Equal(ProductStatus.Active, Product(daysToExpire: 0).Status);

    [Theory]
    [InlineData(10, 10)]
    [InlineData(10, 9.01)]
    [InlineData(10, 11)]
    [InlineData(10, 0)]
    public void Offer_price_needs_minimum_discount_of_10_percent(decimal original, decimal offer)
        => Assert.Throws<DomainException>(() => Product(originalPrice: original, offerPrice: offer));

    [Fact]
    public void Quantity_must_be_positive()
        => Assert.Throws<DomainException>(() => Product(quantity: 0));

    [Fact]
    public void Days_remaining_is_zero_on_expiration_day()
    {
        var product = Product(daysToExpire: 0);

        Assert.Equal(0, product.DaysRemaining(Today));
        Assert.False(product.IsExpired(Today));
        Assert.True(product.IsExpired(Today.AddDays(1)));
    }

    [Theory]
    [InlineData(3, 8.00)]
    [InlineData(2, 6.50)]
    [InlineData(1, 5.00)]
    [InlineData(0, 5.00)]
    public void Progressive_price_follows_the_tiers(int daysToExpire, decimal expected)
    {
        var product = Product(originalPrice: 10m, offerPrice: 9m, daysToExpire: daysToExpire);
        product.EnableProgressiveDiscount(minimumPrice: 1m);

        Assert.Equal(expected, product.CalculateProgressivePrice(Today, Tiers));
        Assert.True(product.ApplyProgressiveDiscount(Today, Tiers));
        Assert.Equal(expected, product.CurrentPrice);
    }

    [Fact]
    public void No_progressive_price_before_the_first_tier()
    {
        var product = Product(daysToExpire: 4);
        product.EnableProgressiveDiscount(minimumPrice: 1m);

        Assert.Null(product.CalculateProgressivePrice(Today, Tiers));
        Assert.False(product.ApplyProgressiveDiscount(Today, Tiers));
        Assert.Equal(9m, product.CurrentPrice);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(2)]
    [InlineData(1)]
    [InlineData(0)]
    public void Calculated_price_never_goes_below_minimum_price(int daysToExpire)
    {
        var product = Product(originalPrice: 10m, offerPrice: 9m, daysToExpire: daysToExpire);
        product.EnableProgressiveDiscount(minimumPrice: 8.50m);

        product.ApplyProgressiveDiscount(Today, Tiers);

        Assert.Equal(8.50m, product.CurrentPrice);
    }

    [Theory]
    [InlineData(3, 7.99)]
    [InlineData(2, 6.49)]
    [InlineData(1, 4.99)]
    public void Calculated_price_is_rounded_down_to_the_cent(int daysToExpire, decimal expected)
    {
        var product = Product(originalPrice: 9.99m, offerPrice: 8.99m, daysToExpire: daysToExpire);
        product.EnableProgressiveDiscount(minimumPrice: 1m);

        Assert.Equal(expected, product.CalculateProgressivePrice(Today, Tiers));
    }

    [Fact]
    public void Recalculation_never_raises_a_lower_manual_price()
    {
        var product = Product(originalPrice: 10m, offerPrice: 9m, daysToExpire: 3);
        product.EnableProgressiveDiscount(minimumPrice: 4m);
        product.ChangeOfferPrice(5m);

        Assert.False(product.ApplyProgressiveDiscount(Today, Tiers));
        Assert.Equal(5m, product.CurrentPrice);
    }

    [Fact]
    public void Progressive_discount_is_off_by_default()
    {
        var product = Product(daysToExpire: 1);

        Assert.Null(product.CalculateProgressivePrice(Today, Tiers));
        Assert.False(product.ApplyProgressiveDiscount(Today, Tiers));
        Assert.Equal(9m, product.CurrentPrice);
    }

    [Fact]
    public void Disabled_progressive_discount_keeps_price()
    {
        var product = Product(daysToExpire: 1);
        product.EnableProgressiveDiscount(minimumPrice: 1m);
        product.DisableProgressiveDiscount();

        Assert.False(product.ApplyProgressiveDiscount(Today, Tiers));
        Assert.Equal(9m, product.CurrentPrice);
    }

    [Fact]
    public void Minimum_price_must_not_exceed_offer_price()
        => Assert.Throws<DomainException>(() => Product(offerPrice: 9m).EnableProgressiveDiscount(9.01m));

    [Fact]
    public void Expired_product_price_is_not_recalculated()
    {
        var product = Product(daysToExpire: 0);
        product.EnableProgressiveDiscount(minimumPrice: 1m);

        var tomorrow = Today.AddDays(1);
        Assert.Null(product.CalculateProgressivePrice(tomorrow, Tiers));
        Assert.False(product.ApplyProgressiveDiscount(tomorrow, Tiers));
    }

    [Fact]
    public void Displayed_discount_is_rounded_percentage_over_original()
    {
        var product = Product(originalPrice: 9.99m, offerPrice: 6.49m);

        Assert.Equal(35, product.DisplayedDiscountPercent);
    }

    [Fact]
    public void Expired_product_cannot_be_reserved()
    {
        var product = Product(daysToExpire: 0);

        Assert.Throws<DomainException>(() => product.Reserve(1, Today.AddDays(1)));
        Assert.Equal(0, product.ReservedQuantity);
    }

    [Fact]
    public void Reserving_all_units_sells_out_and_release_reactivates()
    {
        var product = Product(quantity: 2);

        product.Reserve(2, Today);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
        Assert.Equal(0, product.AvailableQuantity);

        product.ReleaseReservation(1);
        Assert.Equal(ProductStatus.Active, product.Status);
        Assert.Equal(1, product.AvailableQuantity);
    }

    [Fact]
    public void Cannot_reserve_more_than_available()
        => Assert.Throws<DomainException>(() => Product(quantity: 2).Reserve(3, Today));

    [Fact]
    public void Paused_product_cannot_be_reserved()
    {
        var product = Product();
        product.Pause();

        Assert.Throws<DomainException>(() => product.Reserve(1, Today));
    }

    [Fact]
    public void Expired_product_cannot_be_resumed()
    {
        var product = Product(daysToExpire: 0);
        product.Pause();

        Assert.Throws<DomainException>(() => product.Resume(Today.AddDays(1)));
    }

    [Fact]
    public void Available_quantity_discounts_reserved_and_picked_up()
    {
        var product = Product(quantity: 10);
        product.Reserve(3, Today);
        product.ConfirmPickup(2);

        Assert.Equal(1, product.ReservedQuantity);
        Assert.Equal(2, product.PickedUpQuantity);
        Assert.Equal(7, product.AvailableQuantity);
    }

    [Fact]
    public void Quantity_cannot_go_below_reserved_plus_picked_up()
    {
        var product = Product(quantity: 10);
        product.Reserve(3, Today);
        product.ConfirmPickup(2);

        Assert.Throws<DomainException>(() => product.ChangeQuantity(2));
        product.ChangeQuantity(3);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
    }

    [Fact]
    public void Job_marks_product_as_expired_only_after_expiration_day()
    {
        var product = Product(daysToExpire: 0);

        Assert.False(product.MarkAsExpiredIfDue(Today));
        Assert.True(product.MarkAsExpiredIfDue(Today.AddDays(1)));
        Assert.Equal(ProductStatus.Expired, product.Status);
    }
}
