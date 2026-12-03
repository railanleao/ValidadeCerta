using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Entities;

public class Reservation : Entity
{
    public const int MaxActivePerConsumer = 3;

    public static readonly TimeSpan PickupTolerance = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan UndoPickupWindow = TimeSpan.FromHours(12);
    public static readonly TimeSpan ReminderLead = TimeSpan.FromMinutes(30);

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
        Status = ReservationStatus.Active;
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

    public PickupMethod? PickupMethod { get; private set; }

    public DateTimeOffset? PickedUpAt { get; private set; }

    public Guid? ValidatedByUserId { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public CancellationSource? CancelledBy { get; private set; }

    public string? CancellationReason { get; private set; }

    public DateTimeOffset? ExpiredAt { get; private set; }

    public bool CountsAsNoShow { get; private set; }

    public DateTimeOffset? ReminderSentAt { get; private set; }

    public decimal TotalPrice => UnitPrice * Quantity;

    public DateTimeOffset PickupDeadline => ExpiresAt + PickupTolerance;

    public bool IsActive => Status == ReservationStatus.Active;

    public static DateTimeOffset CalculateExpiration(DateTimeOffset now, int reservationWindowMinutes, DateTimeOffset endOfExpirationDay)
    {
        var byWindow = now.AddMinutes(reservationWindowMinutes);
        return byWindow < endOfExpirationDay ? byWindow : endOfExpirationDay;
    }

    public static Reservation Create(
        Store store,
        Product product,
        Consumer consumer,
        int quantity,
        int activeReservations,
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
            throw new DomainException($"Novas reservas estão bloqueadas até {consumer.SuspendedUntil:dd/MM} por reservas não retiradas.");
        if (activeReservations >= MaxActivePerConsumer)
            throw new DomainException($"Você já tem {MaxActivePerConsumer} reservas ativas. Retire ou cancele uma para reservar outra.");
        if (quantity < 1)
            throw new DomainException("Reserve pelo menos 1 unidade.");
        if (quantity > product.AvailableQuantity)
            throw new DomainException($"Só há {product.AvailableQuantity} disponível(is) para reserva.");
        if (expiresAt <= now)
            throw new DomainException("O prazo da reserva deve ser no futuro.");

        product.Reserve(quantity, today);

        return new Reservation(product, consumer, quantity, code, now, expiresAt);
    }

    public bool CanBePickedUp(DateTimeOffset now) => IsActive && now <= PickupDeadline;

    public void ConfirmPickupByQr(Product product, Guid consumerId, DateTimeOffset now)
    {
        EnsureSameProduct(product);

        if (consumerId != ConsumerId)
            throw new DomainException("Esta reserva é de outra pessoa.");

        ConfirmPickup(product, Enums.PickupMethod.StoreQr, validatedByUserId: null, now);
    }

    public void ConfirmPickupByCode(Product product, ReservationCode code, Guid validatedByUserId, DateTimeOffset now)
    {
        EnsureSameProduct(product);

        if (code != Code)
            throw new DomainException("Código de reserva inválido.");

        ConfirmPickup(product, Enums.PickupMethod.StoreCode, validatedByUserId, now);
    }

    public bool CanUndoPickup(DateTimeOffset now)
        => Status == ReservationStatus.PickedUp && PickedUpAt is { } pickedUpAt && now - pickedUpAt <= UndoPickupWindow;

    public void UndoPickup(Product product, DateTimeOffset now)
    {
        EnsureSameProduct(product);

        if (Status != ReservationStatus.PickedUp)
            throw new DomainException("Só retiradas confirmadas podem ser desfeitas.");
        if (!CanUndoPickup(now))
            throw new DomainException("A retirada só pode ser desfeita em até 12 horas.");

        product.UndoPickup(Quantity);
        Status = ReservationStatus.Active;
        PickupMethod = null;
        PickedUpAt = null;
        ValidatedByUserId = null;

        if (now > PickupDeadline)
            Expire(product, now, countsAsNoShow: false);
    }

    public void CancelByConsumer(Product product, DateTimeOffset now)
    {
        EnsureSameProduct(product);
        EnsureActive();

        Cancel(product, CancellationSource.Consumer, reason: null, now);
    }

    public void CancelByStore(Product product, string reason, DateTimeOffset now)
    {
        EnsureSameProduct(product);
        EnsureActive();

        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Informe o motivo do cancelamento.");

        Cancel(product, CancellationSource.Store, reason.Trim(), now);
    }

    public bool ExpireIfDue(Product product, DateTimeOffset now)
    {
        EnsureSameProduct(product);

        if (!IsActive || now <= PickupDeadline)
            return false;

        Expire(product, now, countsAsNoShow: true);
        return true;
    }

    public bool IsReminderDue(DateTimeOffset now)
        => IsActive
            && ReminderSentAt is null
            && ExpiresAt - CreatedAt > ReminderLead
            && now >= ExpiresAt - ReminderLead
            && now < ExpiresAt;

    public void MarkReminderSent(DateTimeOffset now) => ReminderSentAt = now;

    private void ConfirmPickup(Product product, PickupMethod method, Guid? validatedByUserId, DateTimeOffset now)
    {
        EnsureActive();

        if (now > PickupDeadline)
            throw new DomainException("O prazo desta reserva já terminou.");

        product.ConfirmPickup(Quantity);
        Status = ReservationStatus.PickedUp;
        PickupMethod = method;
        PickedUpAt = now;
        ValidatedByUserId = validatedByUserId;
    }

    private void Cancel(Product product, CancellationSource source, string? reason, DateTimeOffset now)
    {
        product.ReleaseReservation(Quantity);
        Status = ReservationStatus.Cancelled;
        CancelledBy = source;
        CancellationReason = reason;
        CancelledAt = now;
    }

    private void Expire(Product product, DateTimeOffset now, bool countsAsNoShow)
    {
        product.ReleaseReservation(Quantity);
        Status = ReservationStatus.Expired;
        ExpiredAt = now;
        CountsAsNoShow = countsAsNoShow;
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new DomainException("Esta reserva não está mais ativa.");
    }

    private void EnsureSameProduct(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (product.Id != ProductId)
            throw new DomainException("O produto não corresponde a esta reserva.");
    }
}
