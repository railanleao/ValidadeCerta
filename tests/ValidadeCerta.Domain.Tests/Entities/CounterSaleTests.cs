using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class CounterSaleTests
{
    [Fact]
    public void Counter_sale_reduces_available_quantity()
    {
        var product = Product(quantity: 10);

        CounterSale.Register(product, 3, Now, Today);

        Assert.Equal(3, product.SoldAtCounterQuantity);
        Assert.Equal(7, product.AvailableQuantity);
        Assert.Equal(3, product.SoldQuantity);
        Assert.Equal(ProductStatus.Active, product.Status);
    }

    [Fact]
    public void Counter_sale_records_price_weight_and_date()
    {
        var product = Product(originalPrice: 10m, offerPrice: 6m, estimatedWeightKg: 0.5m);

        var sale = CounterSale.Register(product, 2, Now, Today);

        Assert.Equal(product.Id, sale.ProductId);
        Assert.Equal(product.StoreId, sale.StoreId);
        Assert.Equal(2, sale.Quantity);
        Assert.Equal(6m, sale.UnitPrice);
        Assert.Equal(10m, sale.OriginalUnitPrice);
        Assert.Equal(12m, sale.RecoveredAmount);
        Assert.Equal(1m, sale.EstimatedWeightKg);
        Assert.Equal(Now, sale.SoldAt);
    }

    [Fact]
    public void Selling_everything_marks_product_as_sold_out()
    {
        var product = Product(quantity: 2);

        CounterSale.Register(product, 2, Now, Today);

        Assert.Equal(0, product.AvailableQuantity);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
        Assert.False(Domain.Entities.Product.VisibleInShowcase(Today).Compile()(product));
    }

    [Fact]
    public void Counter_sale_takes_reservations_into_account()
    {
        var product = Product(quantity: 5);
        product.Reserve(3, Today);

        Assert.Throws<DomainException>(() => CounterSale.Register(product, 3, Now, Today));

        CounterSale.Register(product, 2, Now, Today);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(11)]
    public void Counter_sale_quantity_must_be_between_one_and_available(int quantity)
    {
        var product = Product(quantity: 10);

        Assert.Throws<DomainException>(() => CounterSale.Register(product, quantity, Now, Today));
        Assert.Equal(10, product.AvailableQuantity);
    }

    [Fact]
    public void Counter_sale_of_expired_product_is_not_allowed()
    {
        var product = Product(daysToExpire: 0);

        Assert.Throws<DomainException>(() => CounterSale.Register(product, 1, Now, Today.AddDays(1)));
    }

    [Fact]
    public void Counter_sale_of_paused_product_is_not_allowed()
    {
        var product = Product();
        product.Pause();

        Assert.Throws<DomainException>(() => CounterSale.Register(product, 1, Now, Today));
    }

    [Fact]
    public void Counter_sale_of_sold_out_product_is_not_allowed()
    {
        var product = Product(quantity: 1);
        CounterSale.Register(product, 1, Now, Today);

        Assert.Throws<DomainException>(() => CounterSale.Register(product, 1, Now, Today));
    }

    [Fact]
    public void Quantity_cannot_go_below_what_was_sold_at_the_counter()
    {
        var product = Product(quantity: 10);
        CounterSale.Register(product, 4, Now, Today);

        Assert.Throws<DomainException>(() => product.ChangeQuantity(3));

        product.ChangeQuantity(4);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
    }

    [Fact]
    public void Raising_quantity_of_sold_out_product_puts_it_back_on_sale()
    {
        var product = Product(quantity: 2);
        CounterSale.Register(product, 2, Now, Today);

        product.ChangeQuantity(5);

        Assert.Equal(ProductStatus.Active, product.Status);
        Assert.Equal(3, product.AvailableQuantity);
    }
}
