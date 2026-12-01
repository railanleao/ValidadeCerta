using ProductEntity = ValidadeCerta.Domain.Entities.Product;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class ProductVisibilityTests
{
    private static bool IsVisible(ProductEntity product, DateOnly today)
        => new[] { product }.AsQueryable().Any(ProductEntity.VisibleInShowcase(today));

    [Fact]
    public void Active_product_with_stock_within_validity_is_visible()
        => Assert.True(IsVisible(Product(daysToExpire: 0), Today));

    [Fact]
    public void Product_is_hidden_from_the_day_after_expiration_even_before_the_job_runs()
        => Assert.False(IsVisible(Product(daysToExpire: 0), Today.AddDays(1)));

    [Fact]
    public void Paused_product_is_hidden()
    {
        var product = Product();
        product.Pause();

        Assert.False(IsVisible(product, Today));
    }

    [Fact]
    public void Sold_out_product_is_hidden()
    {
        var product = Product(quantity: 2);
        product.Reserve(2, Today);

        Assert.False(IsVisible(product, Today));
    }
}
