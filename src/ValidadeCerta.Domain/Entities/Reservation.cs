using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Entities;

public class Reservation : Entity
{
    public const int MaxQuantityPerReservation = 5;

    public static readonly TimeSpan PickupTolerance = TimeSpan.FromMinutes(15);

    private Reservation()
    {
    }

    private Reservation(
        Product product,
        Consumer consumer,
        int quantity,
        ReservationCode code,
        DateTimeOffset createdAt,
        DateTimeOffset expiresAt)
    {
        ProductId = product.Id;
        StoreId = product.StoreId;
        ConsumerId = consumer.Id;
        Quantity = quantity;
        UnitPrice = product.CurrentPrice;
        Code = code;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        Status = ReservationStatus.Pending;
    }

    public Guid ProductId { get; private set; }

    public Guid StoreId { get; private set; }

    public Guid ConsumerId { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public ReservationCode Code { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public ReservationStatus Status { get; private set; }

    public DateTimeOffset? PickedUpAt { get; private set; }

    public Guid? ValidatedByUserId { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public CancellationSource? CancelledBy { get; private set; }

    public string? CancellationReason { get; private set; }

    public bool? ConsumerConfirmedPickup { get; private set; }

    public bool CountsAsNoShow { get; private set; }

    public decimal TotalPrice => UnitPrice * Quantity;

    public static DateTimeOffset CalculateExpiration(
        DateTimeOffset now,
        int reservationWindowMinutes,
        DateTimeOffset storeClosesAt,
        DateTimeOffset endOfExpirationDay)
    {
        var byWindow = now.AddMinutes(reservationWindowMinutes);
        var earliest = byWindow < storeClosesAt ? byWindow : storeClosesAt;
        return earliest < endOfExpirationDay ? earliest : endOfExpirationDay;
    }

    public static Reservation Create(
        Store store,
        Product product,
        Consumer consumer,
        int quantity,
        ReservationCode code,
        DateTimeOffset now,
        DateOnly today,
        DateTimeOffset expiresAt)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(consumer);

        if (product.StoreId != store.Id)
            throw new DomainException("O produto não pertence a esta loja.");
        if (!store.CanReceiveReservations)
            throw new DomainException("Esta loja não está recebendo reservas.");
        if (!consumer.EmailConfirmed)
            throw new DomainException("Confirme seu e-mail para reservar.");
        if (consumer.IsSuspended(now))
            throw new DomainException("Sua conta está suspensa para novas reservas.");
        if (quantity is < 1 or > MaxQuantityPerReservation)
            throw new DomainException($"A quantidade deve ser entre 1 e {MaxQuantityPerReservation}.");
        if (expiresAt <= now)
            throw new DomainException("O prazo da reserva deve ser no futuro.");

        product.Reserve(quantity, today);

        return new Reservation(product, consumer, quantity, code, now, expiresAt);
    }

    public void ConfirmPickup(Product product, ReservationCode code, Guid validatedByUserId, DateTimeOffset now)
    {
        EnsureSameProduct(product);
        EnsurePending();

        if (code != Code)
            throw new DomainException("Código de reserva inválido.");
        if (now > ExpiresAt + PickupTolerance)
            throw new DomainException("O prazo desta reserva já terminou.");

        product.ConfirmPickup(Quantity);
        Status = ReservationStatus.PickedUp;
        PickedUpAt = now;
        ValidatedByUserId = validatedByUserId;
    }

    public void CancelByConsumer(Product product, DateTimeOffset now)
    {
        EnsureSameProduct(product);
        EnsurePending();

        if (now > ExpiresAt)
            throw new DomainException("O prazo para cancelar esta reserva já terminou.");

        Cancel(product, CancellationSource.Consumer, reason: null, now);
    }

    public void CancelByStore(Product product, string reason, DateTimeOffset now)
    {
        EnsureSameProduct(product);
        EnsurePending();

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Informe o motivo do cancelamento.");

        Cancel(product, CancellationSource.Store, reason.Trim(), now);
    }

    public bool ExpireIfDue(Product product, DateTimeOffset now)
    {
        EnsureSameProduct(product);

        if (Status != ReservationStatus.Pending || now <= ExpiresAt + PickupTolerance)
            return false;

        Expire(product, countsAsNoShow: true);
        return true;
    }

    public void ExpireDueToProductExpiration(Product product)
    {
        EnsureSameProduct(product);
        EnsurePending();

        Expire(product, countsAsNoShow: false);
    }

    public void RegisterConsumerAnswer(bool pickedUp)
    {
        if (Status is not (ReservationStatus.PickedUp or ReservationStatus.Expired))
            throw new DomainException("Esta reserva não aguarda confirmação.");
        if (ConsumerConfirmedPickup is not null)
            throw new DomainException("A confirmação já foi registrada.");

        ConsumerConfirmedPickup = pickedUp;

        if (Status == ReservationStatus.PickedUp && !pickedUp)
        {
            Status = ReservationStatus.Disputed;
        }
        else if (Status == ReservationStatus.Expired && pickedUp)
        {
            Status = ReservationStatus.Disputed;
            CountsAsNoShow = false;
        }
    }

    private void Cancel(Product product, CancellationSource source, string? reason, DateTimeOffset now)
    {
        product.ReleaseReservation(Quantity);
        Status = ReservationStatus.Cancelled;
        CancelledBy = source;
        CancellationReason = reason;
        CancelledAt = now;
    }

    private void Expire(Product product, bool countsAsNoShow)
    {
        product.ReleaseReservation(Quantity);
        Status = ReservationStatus.Expired;
        CountsAsNoShow = countsAsNoShow;
    }

    private void EnsurePending()
    {
        if (Status != ReservationStatus.Pending)
            throw new DomainException("Só reservas pendentes podem ser alteradas.");
    }

    private void EnsureSameProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (product.Id != ProductId)
            throw new DomainException("O produto não corresponde a esta reserva.");
    }
}
