using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.ValueObjects;

public sealed class ProgressiveDiscountTiers
{
    public static ProgressiveDiscountTiers Default { get; } = new(
    [
        new DiscountTier(3, 20m),
        new DiscountTier(2, 35m),
        new DiscountTier(1, 50m),
    ]);

    private readonly DiscountTier[] _tiers;

    public ProgressiveDiscountTiers(IEnumerable<DiscountTier> tiers)
    {
        ArgumentNullException.ThrowIfNull(tiers);

        _tiers = tiers.OrderBy(t => t.DaysRemaining).ToArray();

        if (_tiers.Length == 0)
            throw new DomainException("Informe ao menos uma faixa de desconto.");
        if (_tiers.Select(t => t.DaysRemaining).Distinct().Count() != _tiers.Length)
            throw new DomainException("Não pode haver duas faixas para os mesmos dias restantes.");

        for (var i = 1; i < _tiers.Length; i++)
        {
            if (_tiers[i].DiscountPercent > _tiers[i - 1].DiscountPercent)
                throw new DomainException("O desconto deve aumentar conforme a validade se aproxima.");
        }
    }

    public IReadOnlyList<DiscountTier> Tiers => _tiers;

    public decimal? DiscountFor(int daysRemaining)
    {
        if (daysRemaining < 0)
            return null;

        return _tiers.FirstOrDefault(t => daysRemaining <= t.DaysRemaining)?.DiscountPercent;
    }
}
