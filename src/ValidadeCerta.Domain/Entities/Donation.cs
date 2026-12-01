using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.Entities;

public class Donation : Entity
{
    private Donation()
    {
    }

    private Donation(Product product, PartnerInstitution institution, int quantity, DateTimeOffset donatedAt)
    {
        ProductId = product.Id;
        StoreId = product.StoreId;
        InstitutionId = institution.Id;
        Quantity = quantity;
        EstimatedWeightKg = product.EstimatedWeightKg * quantity;
        DonatedAt = donatedAt;
    }

    public Guid ProductId { get; private set; }

    public Guid StoreId { get; private set; }

    public Guid InstitutionId { get; private set; }

    public int Quantity { get; private set; }

    public decimal? EstimatedWeightKg { get; private set; }

    public DateTimeOffset DonatedAt { get; private set; }

    public static Donation Create(
        Product product,
        PartnerInstitution institution,
        int quantity,
        DateTimeOffset now,
        DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(institution);

        if (!institution.Approved)
            throw new DomainException("A instituição ainda não foi aprovada para receber doações.");

        product.MarkAsDonated(quantity, today);

        return new Donation(product, institution, quantity, now);
    }
}
