using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.ValueObjects;

public sealed record DiscountTier
{
    public DiscountTier(int daysRemaining, decimal discountPercent)
    {
        if (daysRemaining < 0)
            throw new DomainException("Os dias restantes da faixa não podem ser negativos.");
        if (discountPercent is <= 0 or >= 100)
            throw new DomainException("O desconto da faixa deve estar entre 0% e 100%.");

        DaysRemaining = daysRemaining;
        DiscountPercent = discountPercent;
    }

    public int DaysRemaining { get; }

    public decimal DiscountPercent { get; }
}
