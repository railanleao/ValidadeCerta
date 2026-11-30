using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Entities;

public class Store : Entity
{
    public const int DefaultReservationWindowMinutes = 120;
    public const int MinReservationWindowMinutes = 30;
    public const int MaxReservationWindowMinutes = 24 * 60;

    private Store()
    {
        Name = string.Empty;
        Type = string.Empty;
        Address = string.Empty;
        Location = Point.Empty;
        WhatsApp = string.Empty;
        Document = string.Empty;
        OpeningHours = string.Empty;
        DiscountTiers = ProgressiveDiscountTiers.Default;
    }

    public Store(
        Guid ownerId,
        string name,
        string type,
        string address,
        Point location,
        string whatsApp,
        string openingHours,
        string document)
        : this()
    {
        if (ownerId == Guid.Empty)
            throw new DomainException("O responsável pela loja é obrigatório.");

        OwnerId = ownerId;
        Name = Required(name, "nome");
        Type = Required(type, "tipo");
        Address = Required(address, "endereço");
        Location = location ?? throw new DomainException("A localização no mapa é obrigatória.");
        WhatsApp = Required(whatsApp, "WhatsApp");
        OpeningHours = Required(openingHours, "horário de funcionamento");
        Document = Required(document, "documento (CNPJ ou CPF)");
        Status = StoreStatus.PendingApproval;
        ReservationWindowMinutes = DefaultReservationWindowMinutes;
    }

    public Guid OwnerId { get; private set; }

    public string Name { get; private set; }

    public string Type { get; private set; }

    public string Address { get; private set; }

    public Point Location { get; private set; }

    public string WhatsApp { get; private set; }

    public string OpeningHours { get; private set; }

    public string Document { get; private set; }

    public StoreStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public int ReservationWindowMinutes { get; private set; }

    public ProgressiveDiscountTiers DiscountTiers { get; private set; }

    public bool CanReceiveReservations => Status == StoreStatus.Approved;

    public void Approve()
    {
        Status = StoreStatus.Approved;
        RejectionReason = null;
    }

    public void Reject(string reason)
    {
        RejectionReason = Required(reason, "motivo da recusa");
        Status = StoreStatus.Rejected;
    }

    public void Suspend() => Status = StoreStatus.Suspended;

    public void Deactivate() => Status = StoreStatus.Inactive;

    public void ChangeAddress(string address, Point location)
    {
        Address = Required(address, "endereço");
        Location = location ?? throw new DomainException("A localização no mapa é obrigatória.");
        Status = StoreStatus.PendingApproval;
    }

    public void SetReservationWindow(int minutes)
    {
        if (minutes is < MinReservationWindowMinutes or > MaxReservationWindowMinutes)
            throw new DomainException("O prazo de reserva deve ser entre 30 minutos e 24 horas.");

        ReservationWindowMinutes = minutes;
    }

    public void SetDiscountTiers(ProgressiveDiscountTiers tiers)
        => DiscountTiers = tiers ?? throw new DomainException("Informe as faixas de desconto.");

    private static string Required(string value, string field)
        => string.IsNullOrWhiteSpace(value)
            ? throw new DomainException($"O campo {field} é obrigatório.")
            : value.Trim();
}
