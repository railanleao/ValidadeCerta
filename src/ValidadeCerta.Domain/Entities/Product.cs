using System.Linq.Expressions;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Entities;

public class Product : Entity
{
    public const decimal MinimumOfferDiscountPercent = 10m;

    public static Expression<Func<Product, bool>> VisibleInShowcase(DateOnly today)
        => p => p.Status == ProductStatus.Active
            && p.Quantity - p.ReservedQuantity - p.PickedUpQuantity - p.SoldAtCounterQuantity > 0
            && p.ExpirationDate >= today;

    private Product()
    {
        Name = string.Empty;
        Category = string.Empty;
        Unit = string.Empty;
        PhotoUrl = string.Empty;
    }

    public Product(
        Guid storeId,
        string name,
        string category,
        string unit,
        string photoUrl,
        decimal originalPrice,
        decimal offerPrice,
        DateOnly expirationDate,
        int quantity,
        StorageCondition storageCondition,
        DateOnly today,
        decimal? estimatedWeightKg = null)
        : this()
    {
        if (storeId == Guid.Empty)
            throw new DomainException("A loja do produto é obrigatória.");

        StoreId = storeId;
        Name = Required(name, "nome");
        Category = Required(category, "categoria");
        Unit = Required(unit, "unidade");
        PhotoUrl = Required(photoUrl, "foto");
        StorageCondition = storageCondition;

        if (originalPrice <= 0)
            throw new DomainException("O preço original deve ser maior que zero.");
        OriginalPrice = originalPrice;
        CurrentPrice = ValidateOfferPrice(offerPrice);

        if (expirationDate < today)
            throw new DomainException("Não é permitido anunciar produto vencido.");
        ExpirationDate = expirationDate;

        if (quantity <= 0)
            throw new DomainException("A quantidade deve ser maior que zero.");
        Quantity = quantity;

        if (estimatedWeightKg is <= 0)
            throw new DomainException("O peso estimado deve ser maior que zero.");
        EstimatedWeightKg = estimatedWeightKg;

        Status = ProductStatus.Active;
    }

    public Guid StoreId { get; private set; }

    public string Name { get; private set; }

    public string Category { get; private set; }

    public string Unit { get; private set; }

    public string PhotoUrl { get; private set; }

    public StorageCondition StorageCondition { get; private set; }

    public decimal OriginalPrice { get; private set; }

    public decimal CurrentPrice { get; private set; }

    public decimal? MinimumPrice { get; private set; }

    public bool ProgressiveDiscountEnabled { get; private set; }

    public DateOnly ExpirationDate { get; private set; }

    public int Quantity { get; private set; }

    public int ReservedQuantity { get; private set; }

    public int PickedUpQuantity { get; private set; }

    public int SoldAtCounterQuantity { get; private set; }

    public decimal? EstimatedWeightKg { get; private set; }

    public ProductStatus Status { get; private set; }

    public int AvailableQuantity => Quantity - ReservedQuantity - PickedUpQuantity - SoldAtCounterQuantity;

    public int SoldQuantity => PickedUpQuantity + SoldAtCounterQuantity;

    public int DisplayedDiscountPercent
        => (int)Math.Round((1m - (CurrentPrice / OriginalPrice)) * 100m, MidpointRounding.AwayFromZero);

    public int DaysRemaining(DateOnly today) => ExpirationDate.DayNumber - today.DayNumber;

    public bool IsExpired(DateOnly today) => today > ExpirationDate;

    public void ChangeOfferPrice(decimal offerPrice) => CurrentPrice = ValidateOfferPrice(offerPrice);

    public void UpdateDetails(string name, string category, string unit, StorageCondition storageCondition, decimal? estimatedWeightKg)
    {
        EnsureEditable();

        if (estimatedWeightKg is <= 0)
            throw new DomainException("O peso estimado deve ser maior que zero.");

        Name = Required(name, "nome");
        Category = Required(category, "categoria");
        Unit = Required(unit, "unidade");
        StorageCondition = storageCondition;
        EstimatedWeightKg = estimatedWeightKg;
    }

    public void ChangePrices(decimal originalPrice, decimal offerPrice)
    {
        EnsureEditable();

        if (originalPrice <= 0)
            throw new DomainException("O preço original deve ser maior que zero.");

        var previousOriginal = OriginalPrice;
        OriginalPrice = originalPrice;
        try
        {
            CurrentPrice = ValidateOfferPrice(offerPrice);
        }
        catch
        {
            OriginalPrice = previousOriginal;
            throw;
        }

        if (ProgressiveDiscountEnabled && MinimumPrice > CurrentPrice)
            MinimumPrice = CurrentPrice;
    }

    public void ChangeExpirationDate(DateOnly expirationDate, DateOnly today)
    {
        EnsureEditable();

        if (expirationDate < today)
            throw new DomainException("A data de validade não pode estar no passado.");

        ExpirationDate = expirationDate;
    }

    public void ChangePhoto(string photoUrl)
    {
        EnsureEditable();
        PhotoUrl = Required(photoUrl, "foto");
    }

    public bool IsEditable => Status is not (ProductStatus.Expired or ProductStatus.Donated);

    private void EnsureEditable()
    {
        if (!IsEditable)
            throw new DomainException("Produto vencido ou doado não pode ser editado.");
    }

    public void EnableProgressiveDiscount(decimal minimumPrice)
    {
        if (minimumPrice <= 0)
            throw new DomainException("O preço mínimo deve ser maior que zero.");
        if (minimumPrice > CurrentPrice)
            throw new DomainException("O preço mínimo deve ser menor ou igual ao preço de oferta.");

        MinimumPrice = minimumPrice;
        ProgressiveDiscountEnabled = true;
    }

    public void DisableProgressiveDiscount() => ProgressiveDiscountEnabled = false;

    public decimal? CalculateProgressivePrice(DateOnly today, ProgressiveDiscountTiers tiers)
    {
        ArgumentNullException.ThrowIfNull(tiers);

        if (!ProgressiveDiscountEnabled || MinimumPrice is not { } minimumPrice)
            return null;

        if (tiers.DiscountFor(DaysRemaining(today)) is not { } discountPercent)
            return null;

        var discounted = Money.FloorToCents(OriginalPrice * (1m - (discountPercent / 100m)));
        return Math.Max(discounted, minimumPrice);
    }

    public bool ApplyProgressiveDiscount(DateOnly today, ProgressiveDiscountTiers tiers)
    {
        if (Status is ProductStatus.Expired or ProductStatus.Donated)
            return false;

        if (CalculateProgressivePrice(today, tiers) is not { } calculated || calculated >= CurrentPrice)
            return false;

        CurrentPrice = calculated;
        return true;
    }

    public void ChangeQuantity(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("A quantidade deve ser maior que zero.");
        if (quantity < ReservedQuantity + SoldQuantity)
            throw new DomainException("A quantidade não pode ser menor do que a já reservada ou vendida.");

        Quantity = quantity;
        RefreshStockStatus();
    }

    public void Reserve(int quantity, DateOnly today)
    {
        if (IsExpired(today))
            throw new DomainException("Não é permitido reservar produto vencido.");
        if (Status != ProductStatus.Active)
            throw new DomainException("Este produto não está disponível para reserva.");
        if (quantity <= 0)
            throw new DomainException("A quantidade da reserva deve ser maior que zero.");
        if (quantity > AvailableQuantity)
            throw new DomainException("Produto esgotado.");

        ReservedQuantity += quantity;
        RefreshStockStatus();
    }

    public void ReleaseReservation(int quantity)
    {
        if (quantity <= 0 || quantity > ReservedQuantity)
            throw new DomainException("Quantidade reservada inválida.");

        ReservedQuantity -= quantity;
        RefreshStockStatus();
    }

    public void ConfirmPickup(int quantity)
    {
        if (quantity <= 0 || quantity > ReservedQuantity)
            throw new DomainException("Quantidade reservada inválida.");

        ReservedQuantity -= quantity;
        PickedUpQuantity += quantity;
    }

    public void UndoPickup(int quantity)
    {
        if (quantity <= 0 || quantity > PickedUpQuantity)
            throw new DomainException("Quantidade retirada inválida.");

        PickedUpQuantity -= quantity;
        ReservedQuantity += quantity;
    }

    internal void RegisterCounterSale(int quantity, DateOnly today)
    {
        if (IsExpired(today) || Status == ProductStatus.Expired)
            throw new DomainException("Não é possível registrar venda de produto vencido.");
        if (Status == ProductStatus.Paused)
            throw new DomainException("Reative o anúncio para registrar vendas no balcão.");
        if (Status != ProductStatus.Active)
            throw new DomainException("Este produto não tem quantidade disponível para venda.");
        if (quantity <= 0)
            throw new DomainException("A quantidade vendida deve ser de pelo menos 1.");
        if (quantity > AvailableQuantity)
            throw new DomainException($"A quantidade vendida não pode passar do disponível ({AvailableQuantity}).");

        SoldAtCounterQuantity += quantity;
        RefreshStockStatus();
    }

    public void Pause()
    {
        if (Status is ProductStatus.Expired or ProductStatus.Donated)
            throw new DomainException("Este produto não pode ser pausado.");

        Status = ProductStatus.Paused;
    }

    public void Resume(DateOnly today)
    {
        if (Status != ProductStatus.Paused)
            throw new DomainException("Só produtos pausados podem ser reativados.");
        if (IsExpired(today))
            throw new DomainException("Não é permitido anunciar produto vencido.");

        Status = ProductStatus.Active;
        RefreshStockStatus();
    }

    public bool MarkAsExpiredIfDue(DateOnly today)
    {
        if (!IsExpired(today) || Status is ProductStatus.Expired or ProductStatus.Donated)
            return false;

        Status = ProductStatus.Expired;
        return true;
    }

    internal void MarkAsDonated(int quantity, DateOnly today)
    {
        if (IsExpired(today))
            throw new DomainException("Não é permitido doar produto vencido.");
        if (Status is ProductStatus.Expired or ProductStatus.Donated)
            throw new DomainException("Este produto não pode ser doado.");
        if (quantity <= 0 || quantity > AvailableQuantity)
            throw new DomainException("Só pode ser doada a quantidade disponível.");

        Status = ProductStatus.Donated;
    }

    private void RefreshStockStatus()
    {
        if (Status == ProductStatus.Active && AvailableQuantity == 0)
            Status = ProductStatus.SoldOut;
        else if (Status == ProductStatus.SoldOut && AvailableQuantity > 0)
            Status = ProductStatus.Active;
    }

    private decimal ValidateOfferPrice(decimal offerPrice)
    {
        if (offerPrice <= 0)
            throw new DomainException("O preço de oferta deve ser maior que zero.");

        var maxOfferPrice = OriginalPrice * (1m - (MinimumOfferDiscountPercent / 100m));
        if (offerPrice > maxOfferPrice)
        {
            throw new DomainException(
                $"O preço de oferta deve ter desconto mínimo de {MinimumOfferDiscountPercent:0}% sobre o preço original.");
        }

        return offerPrice;
    }

    private static string Required(string value, string field)
        => string.IsNullOrWhiteSpace(value)
            ? throw new DomainException($"O campo {field} é obrigatório.")
            : value.Trim();
}
