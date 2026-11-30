using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class StoreAndDonationTests
{
    [Fact]
    public void New_store_awaits_approval()
    {
        var store = new Store(Guid.NewGuid(), "Padaria", "Padaria", "Rua B", new Point(0, 0), "94988887777", "06:00-19:00", "12345678909");

        Assert.Equal(StoreStatus.PendingApproval, store.Status);
        Assert.False(store.CanReceiveReservations);
        Assert.Equal(Store.DefaultReservationWindowMinutes, store.ReservationWindowMinutes);
    }

    [Fact]
    public void Rejection_requires_reason()
        => Assert.Throws<DomainException>(() => ApprovedStore().Reject(""));

    [Fact]
    public void Changing_address_sends_store_back_to_approval()
    {
        var store = ApprovedStore();

        store.ChangeAddress("Rua Nova, 1", new Point(1, 1));

        Assert.Equal(StoreStatus.PendingApproval, store.Status);
    }

    [Theory]
    [InlineData(29)]
    [InlineData(24 * 60 + 1)]
    public void Reservation_window_must_be_between_30_minutes_and_24_hours(int minutes)
        => Assert.Throws<DomainException>(() => ApprovedStore().SetReservationWindow(minutes));

    [Fact]
    public void Consumer_first_name_is_exposed_to_store()
        => Assert.Equal("Maria", ConfirmedConsumer().FirstName);

    [Fact]
    public void Consumer_can_share_the_user_account_id()
    {
        var userId = Guid.NewGuid();

        Assert.Equal(userId, new Consumer(userId, "Maria", "maria@example.com").Id);
        Assert.Throws<DomainException>(() => new Consumer(Guid.Empty, "Maria", "maria@example.com"));
    }

    [Fact]
    public void Donation_requires_approved_institution()
    {
        var institution = new PartnerInstitution("Casa Abrigo", "94977776666", "Rua C");

        Assert.Throws<DomainException>(() => Donation.Create(Product(), institution, 1, Now, Today));
    }

    [Fact]
    public void Donation_marks_product_as_donated_and_records_weight()
    {
        var institution = new PartnerInstitution("Casa Abrigo", "94977776666", "Rua C");
        institution.Approve();
        var product = Product(quantity: 5, estimatedWeightKg: 0.5m);
        product.Reserve(2, Today);

        Assert.Throws<DomainException>(() => Donation.Create(product, institution, 4, Now, Today));

        var donation = Donation.Create(product, institution, 3, Now, Today);

        Assert.Equal(ProductStatus.Donated, product.Status);
        Assert.Equal(1.5m, donation.EstimatedWeightKg);
        Assert.Equal(2, product.ReservedQuantity);
    }
}
