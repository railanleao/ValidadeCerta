using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class ProductEditTests
{
    [Fact]
    public void Details_can_be_updated()
    {
        var product = Product();

        product.UpdateDetails("Iogurte grego", "Laticínios", "pote", StorageCondition.Refrigerated, 0.17m);

        Assert.Equal("Iogurte grego", product.Name);
        Assert.Equal("pote", product.Unit);
        Assert.Equal(0.17m, product.EstimatedWeightKg);
    }

    [Fact]
    public void Expiration_date_cannot_move_to_the_past()
    {
        var product = Product(daysToExpire: 3);

        Assert.Throws<DomainException>(() => product.ChangeExpirationDate(Today.AddDays(-1), Today));
        product.ChangeExpirationDate(Today, Today);
        Assert.Equal(Today, product.ExpirationDate);
    }

    [Fact]
    public void Prices_keep_the_minimum_offer_discount()
    {
        var product = Product(originalPrice: 10m, offerPrice: 9m);

        Assert.Throws<DomainException>(() => product.ChangePrices(20m, 19m));
        Assert.Equal(10m, product.OriginalPrice);
        Assert.Equal(9m, product.CurrentPrice);

        product.ChangePrices(20m, 15m);
        Assert.Equal(20m, product.OriginalPrice);
        Assert.Equal(15m, product.CurrentPrice);
    }

    [Fact]
    public void Lowering_the_offer_price_never_leaves_minimum_price_above_it()
    {
        var product = Product(originalPrice: 10m, offerPrice: 9m);
        product.EnableProgressiveDiscount(minimumPrice: 8m);

        product.ChangePrices(10m, 7m);

        Assert.Equal(7m, product.MinimumPrice);
    }

    [Fact]
    public void Expired_product_cannot_be_edited()
    {
        var product = Product(daysToExpire: 0);
        product.MarkAsExpiredIfDue(Today.AddDays(1));

        Assert.False(product.IsEditable);
        Assert.Throws<DomainException>(() => product.ChangePhoto("/uploads/produtos/nova.webp"));
    }
}
