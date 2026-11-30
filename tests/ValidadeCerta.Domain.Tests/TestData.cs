using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Tests;

internal static class TestData
{
    public static readonly DateOnly Today = new(2026, 11, 18);
    public static readonly DateTimeOffset Now = new(2026, 11, 18, 13, 0, 0, TimeSpan.Zero);

    public static Store ApprovedStore()
    {
        var store = new Store(
            ownerId: Guid.NewGuid(),
            name: "Mercadinho Bom Preço",
            type: "Mercadinho",
            address: "Rua A, 100 - Centro",
            location: new Point(-49.9, -6.07),
            whatsApp: "94999999999",
            openingHours: "07:00-20:00",
            document: "11.222.333/0001-81");
        store.Approve();
        return store;
    }

    public static Product Product(
        Guid? storeId = null,
        decimal originalPrice = 10.00m,
        decimal offerPrice = 9.00m,
        int daysToExpire = 5,
        int quantity = 10,
        decimal? estimatedWeightKg = null)
        => new(
            storeId ?? Guid.NewGuid(),
            "Iogurte natural",
            "Laticínios",
            "un",
            "https://cdn.example/foto.webp",
            originalPrice,
            offerPrice,
            Today.AddDays(daysToExpire),
            quantity,
            StorageCondition.Refrigerated,
            Today,
            estimatedWeightKg);

    public static Consumer ConfirmedConsumer()
    {
        var consumer = new Consumer("Maria Silva", "maria@example.com");
        consumer.ConfirmEmail();
        return consumer;
    }

    public static ReservationCode Code(string value = "123456") => new(value);
}
