using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class ReservationConcurrencyTests(PostgresFixture database)
{
    private static readonly DateOnly Today = new(2026, 12, 2);
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 13, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Two_consumers_competing_for_the_last_unit_only_one_succeeds()
    {
        var (productId, storeId) = await SeedProductAsync(quantity: 1);
        var maria = await SeedConsumerAsync("Maria Silva");
        var joao = await SeedConsumerAsync("João Souza");

        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        var firstReservation = await ReserveAsync(first, productId, storeId, maria, "111111");
        var secondReservation = await ReserveAsync(second, productId, storeId, joao, "222222");

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        await using var check = database.CreateContext();
        var product = await check.Products.SingleAsync(p => p.Id == productId);
        Assert.Equal(1, product.ReservedQuantity);
        Assert.Equal(ProductStatus.SoldOut, product.Status);
        Assert.True(await check.Reservations.AnyAsync(r => r.Id == firstReservation.Id));
        Assert.False(await check.Reservations.AnyAsync(r => r.Id == secondReservation.Id));
    }

    [Fact]
    public async Task Confirming_the_same_pickup_twice_at_the_same_time_counts_once()
    {
        var (productId, storeId) = await SeedProductAsync(quantity: 3);
        var maria = await SeedConsumerAsync("Maria Silva");

        Guid reservationId;
        await using (var setup = database.CreateContext())
        {
            var reservation = await ReserveAsync(setup, productId, storeId, maria, "333333");
            await setup.SaveChangesAsync();
            reservationId = reservation.Id;
        }

        await using var first = database.CreateContext();
        await using var second = database.CreateContext();
        await ConfirmAsync(first, reservationId, maria);
        await ConfirmAsync(second, reservationId, maria);

        await first.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        await using var check = database.CreateContext();
        var product = await check.Products.SingleAsync(p => p.Id == productId);
        Assert.Equal(1, product.PickedUpQuantity);
        Assert.Equal(0, product.ReservedQuantity);
        Assert.Equal(ReservationStatus.PickedUp, (await check.Reservations.SingleAsync(r => r.Id == reservationId)).Status);
    }

    [Fact]
    public async Task Check_in_token_is_stored_and_found_after_rotation()
    {
        var (_, storeId) = await SeedProductAsync(quantity: 1);

        string previous;
        await using (var db = database.CreateContext())
        {
            var store = await db.Stores.SingleAsync(s => s.Id == storeId);
            previous = store.CheckInToken;
            store.RotateCheckInToken();
            await db.SaveChangesAsync();
        }

        await using var check = database.CreateContext();
        Assert.False(await check.Stores.AnyAsync(s => s.CheckInToken == previous));
        Assert.Equal(storeId, (await check.Stores.SingleAsync(s => s.Id == storeId)).Id);
        Assert.Equal(Store.CheckInTokenLength, (await check.Stores.SingleAsync(s => s.Id == storeId)).CheckInToken.Length);
    }

    private static async Task<Reservation> ReserveAsync(
        AppDbContext db, Guid productId, Guid storeId, Guid consumerId, string code)
    {
        var product = await db.Products.SingleAsync(p => p.Id == productId);
        var store = await db.Stores.SingleAsync(s => s.Id == storeId);
        var consumer = await db.Consumers.SingleAsync(c => c.Id == consumerId);

        var reservation = Reservation.Create(store, product, consumer, 1, 0, new ReservationCode(code), Now, Today, Now.AddHours(2));
        db.Reservations.Add(reservation);
        return reservation;
    }

    private static async Task ConfirmAsync(AppDbContext db, Guid reservationId, Guid consumerId)
    {
        var reservation = await db.Reservations.SingleAsync(r => r.Id == reservationId);
        var product = await db.Products.SingleAsync(p => p.Id == reservation.ProductId);
        reservation.ConfirmPickupByQr(product, consumerId, Now.AddMinutes(10));
    }

    private async Task<(Guid ProductId, Guid StoreId)> SeedProductAsync(int quantity)
    {
        await using var db = database.CreateContext();
        var store = new Store(
            Guid.NewGuid(),
            "Mercadinho Teste",
            "Mercadinho",
            "Rua A, 100",
            new Point(-49.9, -6.07) { SRID = Store.Srid },
            "94999999999",
            "07:00-20:00",
            "11.222.333/0001-81");
        store.Approve();

        var product = new Product(
            store.Id, "Iogurte", "Laticínios", "unidade", "/img/produto-exemplo.svg",
            10m, 6m, Today.AddDays(3), quantity, StorageCondition.Refrigerated, Today);

        db.Stores.Add(store);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return (product.Id, store.Id);
    }

    private async Task<Guid> SeedConsumerAsync(string name)
    {
        await using var db = database.CreateContext();
        var consumer = new Consumer(name, $"{Guid.NewGuid():N}@example.test");
        consumer.ConfirmEmail();
        db.Consumers.Add(consumer);
        await db.SaveChangesAsync();
        return consumer.Id;
    }
}
