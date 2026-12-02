using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.Entities;

public class CounterSale : Entity
{
    private CounterSale()
    {
    }

    private CounterSale(Product product, int quantity, DateTimeOffset soldAt)
    {
        ProductId = product.Id;
        StoreId = product.StoreId;
        Quantity = quantity;
        UnitPrice = product.CurrentPrice;
        OriginalUnitPrice = product.OriginalPrice;
        EstimatedWeightKg = product.EstimatedWeightKg * quantity;
        SoldAt = soldAt;
    }

    public Guid ProductId { get; private set; }

    public Guid StoreId { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal OriginalUnitPrice { get; private set; }

    public decimal? EstimatedWeightKg { get; private set; }

    public DateTimeOffset SoldAt { get; private set; }

    public decimal RecoveredAmount => UnitPrice * Quantity;

    public static CounterSale Register(Product product, int quantity, DateTimeOffset now, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(product);

        product.RegisterCounterSale(quantity, today);

        return new CounterSale(product, quantity, now);
    }
}
