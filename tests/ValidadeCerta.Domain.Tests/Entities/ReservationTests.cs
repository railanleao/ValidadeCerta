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

    private Reservation Reserve(Product product, int quantity = 2)
        => Reservation.Create(_store, product, _consumer, quantity, Code(), Now, Today, _expiresAt);

    [Fact]
    public void Creating_reservation_freezes_price_and_reserves_stock()
    {
        var product = NewProduct();

        var reservation = Reserve(product, quantity: 2);
        product.ChangeOfferPrice(5m);

        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(9m, reservation.UnitPrice);
        Assert.Equal(18m, reservation.TotalPrice);
        Assert.Equal("123456", reservation.Code.Value);
        Assert.Equal(8, product.AvailableQuantity);
    }

    [Fact]
    public void Expired_product_cannot_be_reserved()
    {
        var product = NewProduct(daysToExpire: 0);

        Assert.Throws<DomainException>(
            () => Reservation.Create(_store, product, _consumer, 1, Code(), Now.AddDays(1), Today.AddDays(1), _expiresAt.AddDays(1)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Quantity_must_be_between_1_and_5(int quantity)
        => Assert.Throws<DomainException>(() => Reserve(NewProduct(), quantity));

    [Fact]
    public void Consumer_without_confirmed_email_cannot_reserve()
    {
        var consumer = new Consumer("João", "joao@example.com");

        Assert.Throws<DomainException>(
            () => Reservation.Create(_store, NewProduct(), consumer, 1, Code(), Now, Today, _expiresAt));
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
    public void Pickup_with_correct_code_moves_stock_to_picked_up()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        var validator = Guid.NewGuid();

        reservation.ConfirmPickup(product, Code(), validator, Now.AddMinutes(30));

        Assert.Equal(ReservationStatus.PickedUp, reservation.Status);
        Assert.Equal(validator, reservation.ValidatedByUserId);
        Assert.Equal(2, product.PickedUpQuantity);
        Assert.Equal(0, product.ReservedQuantity);
    }

    [Fact]
    public void Pickup_with_wrong_code_fails()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        Assert.Throws<DomainException>(
            () => reservation.ConfirmPickup(product, Code("999999"), Guid.NewGuid(), Now));
    }

    [Fact]
    public void Pickup_is_allowed_within_tolerance_and_rejected_after()
    {
        var product = NewProduct();
        var late = Reserve(product);
        late.ConfirmPickup(product, Code(), Guid.NewGuid(), _expiresAt.AddMinutes(15));
        Assert.Equal(ReservationStatus.PickedUp, late.Status);

        var tooLate = Reserve(product);
        Assert.Throws<DomainException>(
            () => tooLate.ConfirmPickup(product, Code(), Guid.NewGuid(), _expiresAt.AddMinutes(16)));
    }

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
    public void Store_cancellation_requires_reason()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        Assert.Throws<DomainException>(() => reservation.CancelByStore(product, " ", Now));
        reservation.CancelByStore(product, "Produto avariado", Now);
        Assert.Equal(CancellationSource.Store, reservation.CancelledBy);
        Assert.False(reservation.CountsAsNoShow);
    }

    [Fact]
    public void Only_pending_reservations_can_be_cancelled()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickup(product, Code(), Guid.NewGuid(), Now);

        Assert.Throws<DomainException>(() => reservation.CancelByConsumer(product, Now));
    }

    [Fact]
    public void Reservation_expires_after_tolerance_and_counts_as_no_show()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        Assert.False(reservation.ExpireIfDue(product, _expiresAt.AddMinutes(15)));
        Assert.True(reservation.ExpireIfDue(product, _expiresAt.AddMinutes(16)));

        Assert.Equal(ReservationStatus.Expired, reservation.Status);
        Assert.True(reservation.CountsAsNoShow);
        Assert.Equal(10, product.AvailableQuantity);
    }

    [Fact]
    public void Expiration_due_to_product_expiration_does_not_count_as_no_show()
    {
        var product = NewProduct();
        var reservation = Reserve(product);

        reservation.ExpireDueToProductExpiration(product);

        Assert.Equal(ReservationStatus.Expired, reservation.Status);
        Assert.False(reservation.CountsAsNoShow);
    }

    [Fact]
    public void Picked_up_but_consumer_says_no_becomes_disputed()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ConfirmPickup(product, Code(), Guid.NewGuid(), Now);

        reservation.RegisterConsumerAnswer(pickedUp: false);

        Assert.Equal(ReservationStatus.Disputed, reservation.Status);
    }

    [Fact]
    public void Expired_but_consumer_says_yes_becomes_disputed_without_no_show()
    {
        var product = NewProduct();
        var reservation = Reserve(product);
        reservation.ExpireIfDue(product, _expiresAt.AddHours(1));

        reservation.RegisterConsumerAnswer(pickedUp: true);

        Assert.Equal(ReservationStatus.Disputed, reservation.Status);
        Assert.False(reservation.CountsAsNoShow);
    }

    [Fact]
    public void Expiration_is_the_earliest_of_window_closing_and_end_of_day()
    {
        var endOfDay = new DateTimeOffset(2026, 11, 19, 3, 0, 0, TimeSpan.Zero);

        Assert.Equal(Now.AddHours(2), Reservation.CalculateExpiration(Now, 120, Now.AddHours(5), endOfDay));
        Assert.Equal(Now.AddHours(1), Reservation.CalculateExpiration(Now, 120, Now.AddHours(1), endOfDay));
        Assert.Equal(endOfDay, Reservation.CalculateExpiration(Now, 24 * 60, Now.AddDays(1), endOfDay));
    }
}
