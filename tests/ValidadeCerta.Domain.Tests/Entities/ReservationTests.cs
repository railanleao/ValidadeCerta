using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using static ValidadeCerta.Domain.Tests.TestData;

namespace ValidadeCerta.Domain.Tests.Entities;

public class ReservationTests
{
    private readonly Store _store = ApprovedStore();
    private readonly Consumer _consumer = ConfirmedConsumer();
    private readonly DateTimeOffset _expiresAt = Now.AddHours(2);

    private Product NewProduct(int quantity = 10, int daysToExpire = 3)
        => Product(storeId: _store.Id, quantity: quantity, daysToExpire: daysToExpire);

    private Reservation Reserve(Product product, int quantity = 2, int activeReservations = 0)
        => Reservation.Create(_store, product, _consumer, quantity, activeReservations, Code(), Now, Today, _expiresAt);

    [Fact]
    public void Creating_reservation_freezes_price_and_reserves_stock()
    {
        var product = NewProduct();

        var reservation = Reserve(product, quantity: 2);
        product.ChangeOfferPrice(5m);

        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Equal(9m, reservation.UnitPrice);
        Assert.Equal(18m, reservation.TotalPrice);
        Assert.Equal("123456", reservation.Code.Value);
        Assert.Equal(_store.Id, reservation.StoreId);
        Assert.Equal(_consumer.Id, reservation.ConsumerId);
        Assert.Equal(8, product.AvailableQuantity);
        Assert.Equal(2, product.ReservedQuantity);
    }

    [Fact]
    public void Can_reserve_everything_available_and_product_sells_out()
    {
        var product = NewProduct(quantity: 7);

        Reserve(product, quantity: 7);

        Assert.Equal(0, product.AvailableQuantity);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Quantity_must_be_at_least_one(int quantity)
        => Assert.Throws<DomainException>(() => Reserve(NewProduct(), quantity));

    [Fact]
    public void Cannot_reserve_more_than_available()
    {
        var product = NewProduct(quantity: 5);
        CounterSale.Register(product, 2, Now, Today);

        var error = Assert.Throws<DomainException>(() => Reserve(product, quantity: 4));

        Assert.Contains("Só há 3", error.Message);
        Assert.Equal(0, product.ReservedQuantity);
    }

    [Fact]
    public void Expired_product_cannot_be_reserved()
    {
        var product = NewProduct(daysToExpire: 0);

        Assert.Throws<DomainException>(
            () => Reservation.Create(_store, product, _consumer, 1, 0, Code(), Now.AddDays(1), Today.AddDays(1), _expiresAt.AddDays(1)));
    }

    [Fact]
    public void Paused_product_cannot_be_reserved()
    {
        var product = NewProduct();
        product.Pause();

        Assert.Throws<DomainException>(() => Reserve(product));
    }

    [Fact]
    public void Consumer_without_confirmed_email_cannot_reserve()
    {
        var consumer = new Consumer("João", "joao@example.com");

        Assert.Throws<DomainException>(
            () => Reservation.Create(_store, NewProduct(), consumer, 1, 0, Code(), Now, Today, _expiresAt));
    }

    [Fact]
    public void Suspended_consumer_cannot_reserve()
    {
        _consumer.Suspend(Now.AddDays(7));

        Assert.Throws<DomainException>(() => Reserve(NewProduct()));
    }

    [Fact]
    public void Store_not_approved_cannot_receive_reservations()
    {
        _store.Suspend();

        Assert.Throws<DomainException>(() => Reserve(NewProduct()));
    }

    [Fact]
    public void Consumer_is_limited_to_three_active_reservations()
    {
        var product = NewProduct();

        Reserve(product, quantity: 1, activeReservations: 2);
        var error = Assert.Throws<DomainException>(() => Reserve(product, quantity: 1, activeReservations: 3));

        Assert.Contains("3 reservas ativas", error.Message);
        Assert.Equal(1, product.ReservedQuantity);
    }

    [Fact]
    public void Qr_pickup_moves_stock_to_picked_up_and_records_method()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        var pickedUpAt = Now.AddMinutes(30);

        reservation.ConfirmPickupByQr(product, _consumer.Id, pickedUpAt);

        Assert.Equal(ReservationStatus.PickedUp, reservation.Status);
        Assert.Equal(PickupMethod.StoreQr, reservation.PickupMethod);
        Assert.Equal(pickedUpAt, reservation.PickedUpAt);
        Assert.Null(reservation.ValidatedByUserId);
        Assert.Equal(2, product.PickedUpQuantity);
        Assert.Equal(0, product.ReservedQuantity);
        Assert.Equal(8, product.AvailableQuantity);
    }

    [Fact]
    public void Qr_pickup_of_someone_else_reservation_fails()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        Assert.Throws<DomainException>(() => reservation.ConfirmPickupByQr(product, Guid.NewGuid(), Now));
        Assert.Equal(ReservationStatus.Active, reservation.Status);
    }

    [Fact]
    public void Confirming_twice_does_not_pick_up_twice()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickupByQr(product, _consumer.Id, Now);

        Assert.Throws<DomainException>(() => reservation.ConfirmPickupByQr(product, _consumer.Id, Now));
        Assert.Throws<DomainException>(() => reservation.ConfirmPickupByCode(product, Code(), Guid.NewGuid(), Now));
        Assert.Equal(2, product.PickedUpQuantity);
    }

    [Fact]
    public void Code_pickup_records_store_user_and_method()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        var storeUser = Guid.NewGuid();

        reservation.ConfirmPickupByCode(product, Code(), storeUser, Now.AddMinutes(10));

        Assert.Equal(PickupMethod.StoreCode, reservation.PickupMethod);
        Assert.Equal(storeUser, reservation.ValidatedByUserId);
        Assert.Equal(2, product.PickedUpQuantity);
    }

    [Fact]
    public void Code_pickup_with_wrong_code_fails()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        Assert.Throws<DomainException>(() => reservation.ConfirmPickupByCode(product, Code("999999"), Guid.NewGuid(), Now));
        Assert.Equal(0, product.PickedUpQuantity);
    }

    [Fact]
    public void Pickup_is_allowed_within_tolerance_and_rejected_after()
    {
        var product = NewProduct();
        var late = Reserve(product);
        late.ConfirmPickupByQr(product, _consumer.Id, _expiresAt.AddMinutes(15));
        Assert.Equal(ReservationStatus.PickedUp, late.Status);

        var tooLate = Reserve(product);
        Assert.False(tooLate.CanBePickedUp(_expiresAt.AddMinutes(16)));
        Assert.Throws<DomainException>(() => tooLate.ConfirmPickupByQr(product, _consumer.Id, _expiresAt.AddMinutes(16)));
    }

    [Fact]
    public void Undo_pickup_returns_reservation_to_active()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickupByQr(product, _consumer.Id, Now);

        reservation.UndoPickup(product, Now.AddMinutes(5));

        Assert.Equal(ReservationStatus.Active, reservation.Status);
        Assert.Null(reservation.PickupMethod);
        Assert.Null(reservation.PickedUpAt);
        Assert.Equal(0, product.PickedUpQuantity);
        Assert.Equal(2, product.ReservedQuantity);
        Assert.Equal(8, product.AvailableQuantity);
    }

    [Fact]
    public void Undo_pickup_after_deadline_expires_without_no_show()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickupByQr(product, _consumer.Id, _expiresAt);

        reservation.UndoPickup(product, _expiresAt.AddHours(1));

        Assert.Equal(ReservationStatus.Expired, reservation.Status);
        Assert.False(reservation.CountsAsNoShow);
        Assert.Equal(0, product.ReservedQuantity);
        Assert.Equal(10, product.AvailableQuantity);
    }

    [Fact]
    public void Undo_pickup_is_limited_to_12_hours()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickupByQr(product, _consumer.Id, Now);

        Assert.True(reservation.CanUndoPickup(Now.AddHours(12)));
        Assert.False(reservation.CanUndoPickup(Now.AddHours(12).AddMinutes(1)));
        Assert.Throws<DomainException>(() => reservation.UndoPickup(product, Now.AddHours(13)));
    }

    [Fact]
    public void Only_picked_up_reservations_can_be_undone()
        => Assert.Throws<DomainException>(() => Reserve(NewProduct()).UndoPickup(NewProduct(), Now));

    [Fact]
    public void Consumer_cancellation_returns_stock()
    {
        var product = NewProduct(quantity: 2);
        var reservation = Reserve(product, quantity: 2);
        Assert.Equal(ProductStatus.SoldOut, product.Status);

        reservation.CancelByConsumer(product, Now.AddMinutes(10));

        Assert.Equal(ReservationStatus.Cancelled, reservation.Status);
        Assert.Equal(CancellationSource.Consumer, reservation.CancelledBy);
        Assert.Equal(ProductStatus.Active, product.Status);
        Assert.Equal(2, product.AvailableQuantity);
    }

    [Fact]
    public void Store_cancellation_requires_reason_and_does_not_count_as_no_show()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        Assert.Throws<DomainException>(() => reservation.CancelByStore(product, " ", Now));
        reservation.CancelByStore(product, " Produto avariado ", Now);

        Assert.Equal(CancellationSource.Store, reservation.CancelledBy);
        Assert.Equal("Produto avariado", reservation.CancellationReason);
        Assert.False(reservation.CountsAsNoShow);
        Assert.Equal(10, product.AvailableQuantity);
    }

    [Fact]
    public void Only_active_reservations_can_be_cancelled()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickupByQr(product, _consumer.Id, Now);

        Assert.Throws<DomainException>(() => reservation.CancelByConsumer(product, Now));
        Assert.Throws<DomainException>(() => reservation.CancelByStore(product, "Motivo", Now));
    }

    [Fact]
    public void Reservation_expires_after_tolerance_and_counts_as_no_show()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        var expiredAt = _expiresAt.AddMinutes(16);

        Assert.False(reservation.ExpireIfDue(product, _expiresAt.AddMinutes(15)));
        Assert.True(reservation.ExpireIfDue(product, expiredAt));

        Assert.Equal(ReservationStatus.Expired, reservation.Status);
        Assert.Equal(expiredAt, reservation.ExpiredAt);
        Assert.True(reservation.CountsAsNoShow);
        Assert.Equal(10, product.AvailableQuantity);
    }

    [Fact]
    public void Picked_up_reservation_does_not_expire()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickupByQr(product, _consumer.Id, Now);

        Assert.False(reservation.ExpireIfDue(product, _expiresAt.AddDays(1)));
        Assert.Equal(ReservationStatus.PickedUp, reservation.Status);
    }

    [Fact]
    public void Reminder_is_due_in_the_last_30_minutes_once()
    {
        var reservation = Reserve(NewProduct());

        Assert.False(reservation.IsReminderDue(_expiresAt.AddMinutes(-31)));
        Assert.True(reservation.IsReminderDue(_expiresAt.AddMinutes(-30)));
        Assert.False(reservation.IsReminderDue(_expiresAt));

        reservation.MarkReminderSent(_expiresAt.AddMinutes(-29));
        Assert.False(reservation.IsReminderDue(_expiresAt.AddMinutes(-20)));
    }

    [Fact]
    public void Short_reservations_get_no_reminder()
    {
        var reservation = Reservation.Create(_store, NewProduct(), _consumer, 1, 0, Code(), Now, Today, Now.AddMinutes(30));

        Assert.False(reservation.IsReminderDue(Now.AddMinutes(10)));
    }

    [Fact]
    public void Expiration_is_the_earliest_of_window_and_end_of_expiration_day()
    {
        var endOfDay = new DateTimeOffset(2026, 11, 19, 3, 0, 0, TimeSpan.Zero);

        Assert.Equal(Now.AddHours(2), Reservation.CalculateExpiration(Now, 120, endOfDay));
        Assert.Equal(endOfDay, Reservation.CalculateExpiration(Now, 24 * 60, endOfDay));
    }
}
