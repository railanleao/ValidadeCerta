using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class StoreTests
{
    private static Store PendingStore()
        => new(Guid.NewGuid(), "Padaria", "Padaria", "Rua B, 10", Store.CreateLocation(-6.07, -49.9), "(94) 98888-7777", "06:00-19:00", "529.982.247-25");

    [Fact]
    public void Location_is_a_geographic_point_with_srid_4326()
    {
        var point = Store.CreateLocation(latitude: -6.0675, longitude: -49.9037);

        Assert.Equal(4326, point.SRID);
        Assert.Equal(-49.9037, point.X);
        Assert.Equal(-6.0675, point.Y);
    }

    [Theory]
    [InlineData(-91, 0)]
    [InlineData(91, 0)]
    [InlineData(0, -181)]
    [InlineData(0, 181)]
    public void Location_outside_valid_range_is_rejected(double latitude, double longitude)
        => Assert.Throws<DomainException>(() => Store.CreateLocation(latitude, longitude));

    [Fact]
    public void Document_and_whatsapp_are_stored_as_digits()
    {
        var store = PendingStore();

        Assert.Equal("52998224725", store.Document);
        Assert.Equal("94988887777", store.WhatsApp);
    }

    [Fact]
    public void Invalid_document_is_rejected()
        => Assert.Throws<DomainException>(
            () => new Store(Guid.NewGuid(), "Loja", "Mercadinho", "Rua A", Store.CreateLocation(0, 0), "94988887777", "8h-18h", "123.456.789-00"));

    [Fact]
    public void Invalid_whatsapp_is_rejected()
        => Assert.Throws<DomainException>(
            () => new Store(Guid.NewGuid(), "Loja", "Mercadinho", "Rua A", Store.CreateLocation(0, 0), "8888-7777", "8h-18h", "52998224725"));

    [Fact]
    public void Missing_location_is_rejected()
        => Assert.Throws<DomainException>(
            () => new Store(Guid.NewGuid(), "Loja", "Mercadinho", "Rua A", Point.Empty, "94988887777", "8h-18h", "52998224725"));

    [Fact]
    public void Only_approved_stores_are_visible_in_showcase()
    {
        var pending = PendingStore();
        var approved = PendingStore();
        approved.Approve();
        var rejected = PendingStore();
        rejected.Reject("Documento ilegível");
        var suspended = PendingStore();
        suspended.Approve();
        suspended.Suspend();

        var visible = new[] { pending, approved, rejected, suspended }.AsQueryable().Where(Store.VisibleInShowcase).ToList();

        Assert.Equal([approved], visible);
    }

    [Fact]
    public void Editing_a_rejected_store_resubmits_it_for_approval()
    {
        var store = PendingStore();
        store.Reject("Foto da fachada ausente");

        store.UpdateDetails("Padaria Nova", "Padaria", "94988887777", "06:00-19:00", "52998224725");

        Assert.Equal(StoreStatus.PendingApproval, store.Status);
        Assert.Null(store.RejectionReason);
    }

    [Fact]
    public void Editing_details_keeps_an_approved_store_approved()
    {
        var store = ApprovedStore();

        store.UpdateDetails("Novo nome", "Mercadinho", "94999999999", "07:00-21:00", "11222333000181");

        Assert.Equal(StoreStatus.Approved, store.Status);
    }

    [Fact]
    public void Same_address_and_location_does_not_require_new_approval()
    {
        var store = ApprovedStore();

        store.ChangeAddress(store.Address, Store.CreateLocation(store.Location.Y, store.Location.X));

        Assert.Equal(StoreStatus.Approved, store.Status);
    }

    [Fact]
    public void Only_pending_stores_can_be_rejected()
        => Assert.Throws<DomainException>(() => ApprovedStore().Reject("Motivo"));
}
