using System.Linq.Expressions;
using System.Security.Cryptography;
using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Entities;

public class Store : Entity
{
    public const int Srid = 4326;
    public const int DefaultReservationWindowMinutes = 120;
    public const int MinReservationWindowMinutes = 30;
    public const int MaxReservationWindowMinutes = 24 * 60;
    public const int CheckInTokenLength = 16;
    private const string CheckInTokenAlphabet = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static readonly Expression<Func<Store, bool>> VisibleInShowcase = s => s.Status == StoreStatus.Approved;

    private Store()
    {
        Name = string.Empty;
        Type = string.Empty;
        Address = string.Empty;
        Location = Point.Empty;
        WhatsApp = string.Empty;
        Document = string.Empty;
        OpeningHours = string.Empty;
        CheckInToken = string.Empty;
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
        Address = Required(address, "endereço");
        Location = ValidLocation(location);
        SetDetails(name, type, whatsApp, openingHours, document);
        Status = StoreStatus.PendingApproval;
        ReservationWindowMinutes = DefaultReservationWindowMinutes;
        CheckInToken = NewCheckInToken();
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

    public string CheckInToken { get; private set; }

    public bool CanReceiveReservations => Status == StoreStatus.Approved;

    public static Point CreateLocation(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || latitude is < -90 or > 90 || double.IsNaN(longitude) || longitude is < -180 or > 180)
            throw new DomainException("Localização no mapa inválida.");

        return new Point(longitude, latitude) { SRID = Srid };
    }

    public void Approve()
    {
        if (Status is not (StoreStatus.PendingApproval or StoreStatus.Rejected or StoreStatus.Suspended))
            throw new DomainException("Esta loja não está aguardando aprovação.");

        Status = StoreStatus.Approved;
        RejectionReason = null;
    }

    public void Reject(string reason)
    {
        if (Status != StoreStatus.PendingApproval)
            throw new DomainException("Só lojas aguardando aprovação podem ser recusadas.");

        RejectionReason = Required(reason, "motivo da recusa");
        Status = StoreStatus.Rejected;
    }

    public void Suspend() => Status = StoreStatus.Suspended;

    public void Deactivate() => Status = StoreStatus.Inactive;

    public void UpdateDetails(string name, string type, string whatsApp, string openingHours, string document)
    {
        SetDetails(name, type, whatsApp, openingHours, document);
        ResubmitIfRejected();
    }

    public void ChangeAddress(string address, Point location)
    {
        var newAddress = Required(address, "endereço");
        var newLocation = ValidLocation(location);

        if (newAddress == Address && newLocation.EqualsExact(Location))
            return;

        Address = newAddress;
        Location = newLocation;

        if (Status is StoreStatus.Approved or StoreStatus.Rejected)
        {
            Status = StoreStatus.PendingApproval;
            RejectionReason = null;
        }
    }

    public void SetReservationWindow(int minutes)
    {
        if (minutes is < MinReservationWindowMinutes or > MaxReservationWindowMinutes)
            throw new DomainException("O prazo de reserva deve ser entre 30 minutos e 24 horas.");

        ReservationWindowMinutes = minutes;
    }

    public void RotateCheckInToken() => CheckInToken = NewCheckInToken();

    public static string NewCheckInToken() => RandomNumberGenerator.GetString(CheckInTokenAlphabet, CheckInTokenLength);

    public void SetDiscountTiers(ProgressiveDiscountTiers tiers)
        => DiscountTiers = tiers ?? throw new DomainException("Informe as faixas de desconto.");

    private void SetDetails(string name, string type, string whatsApp, string openingHours, string document)
    {
        Name = Required(name, "nome");
        Type = Required(type, "tipo");
        OpeningHours = Required(openingHours, "horário de funcionamento");

        WhatsApp = BrazilianDocument.NormalizeWhatsApp(whatsApp)
            ?? throw new DomainException("Informe um WhatsApp válido, com DDD.");

        if (!BrazilianDocument.IsValid(document))
            throw new DomainException("Informe um CNPJ ou CPF válido.");
        Document = BrazilianDocument.Digits(document);
    }

    private void ResubmitIfRejected()
    {
        if (Status != StoreStatus.Rejected)
            return;

        Status = StoreStatus.PendingApproval;
        RejectionReason = null;
    }

    private static Point ValidLocation(Point? location)
    {
        if (location is null || location.IsEmpty)
            throw new DomainException("A localização no mapa é obrigatória.");

        return CreateLocation(location.Y, location.X);
    }

    private static string Required(string value, string field)
        => string.IsNullOrWhiteSpace(value)
            ? throw new DomainException($"O campo {field} é obrigatório.")
            : value.Trim();
}
