using Microsoft.EntityFrameworkCore;
using ValidadeCerta.Application.Images;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Infrastructure.Persistence;
using ValidadeCerta.Web.Common;

namespace ValidadeCerta.Web.Products;

public sealed record ProductData(
    string Name,
    string Category,
    string Unit,
    decimal OriginalPrice,
    decimal OfferPrice,
    decimal? MinimumPrice,
    bool ProgressiveDiscountEnabled,
    DateOnly ExpirationDate,
    int Quantity,
    StorageCondition StorageCondition,
    decimal? EstimatedWeightKg);

public sealed record PhotoUpload(Stream Content, long Length);

public sealed class ProductService(
    AppDbContext db,
    IImageProcessor imageProcessor,
    IImageStorage imageStorage,
    BusinessClock clock,
    ILogger<ProductService> logger)
{
    public const long MaxUploadBytes = 10 * 1024 * 1024;
    private const string PhotoFolder = "produtos";
    private const string PendingPhoto = "pending";

    public static readonly IReadOnlyList<string> Categories =
        ["Hortifrúti", "Padaria", "Laticínios", "Frios", "Carnes", "Peixes", "Mercearia", "Congelados", "Bebidas não alcoólicas", "Outros"];

    public static readonly IReadOnlyList<string> Units =
        ["unidade", "kg", "bandeja", "pacote", "pote", "dúzia", "litro", "maço"];

    public DateOnly Today => clock.Today;

    public async Task<List<Product>> ListAsync(Guid ownerId)
    {
        var storeId = await StoreIdAsync(ownerId);
        if (storeId is null)
            return [];

        return await db.Products.AsNoTracking()
            .Where(p => p.StoreId == storeId)
            .OrderBy(p => p.ExpirationDate)
            .ThenBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Product?> GetAsync(Guid ownerId, Guid productId)
    {
        var storeId = await StoreIdAsync(ownerId);
        return storeId is null
            ? null
            : await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId && p.StoreId == storeId);
    }

    public Task<bool> HasStoreAsync(Guid ownerId) => db.Stores.AnyAsync(s => s.OwnerId == ownerId);

    public async Task<Product> CreateAsync(Guid ownerId, ProductData data, PhotoUpload photo)
    {
        var storeId = await StoreIdAsync(ownerId) ?? throw new DomainException("Cadastre sua loja antes de anunciar produtos.");

        var product = new Product(
            storeId, data.Name, data.Category, data.Unit, PendingPhoto,
            data.OriginalPrice, data.OfferPrice, data.ExpirationDate, data.Quantity,
            data.StorageCondition, clock.Today, data.EstimatedWeightKg);
        ApplyProgressiveDiscount(product, data);

        var photoUrl = await SavePhotoAsync(photo);
        try
        {
            product.ChangePhoto(photoUrl);
            db.Products.Add(product);
            await db.SaveChangesAsync();
            return product;
        }
        catch
        {
            await TryDeletePhotoAsync(photoUrl);
            throw;
        }
    }

    public async Task UpdateAsync(Guid ownerId, Guid productId, ProductData data, PhotoUpload? photo)
    {
        var product = await FindOwnedAsync(ownerId, productId);
        var previousPhoto = product.PhotoUrl;
        string? newPhoto = null;

        product.UpdateDetails(data.Name, data.Category, data.Unit, data.StorageCondition, data.EstimatedWeightKg);
        product.ChangePrices(data.OriginalPrice, data.OfferPrice);
        product.ChangeExpirationDate(data.ExpirationDate, clock.Today);
        product.ChangeQuantity(data.Quantity);
        ApplyProgressiveDiscount(product, data);

        try
        {
            if (photo is not null)
            {
                newPhoto = await SavePhotoAsync(photo);
                product.ChangePhoto(newPhoto);
            }

            await db.SaveChangesAsync();
        }
        catch
        {
            if (newPhoto is not null)
                await TryDeletePhotoAsync(newPhoto);
            throw;
        }

        if (newPhoto is not null)
            await TryDeletePhotoAsync(previousPhoto);
    }

    public async Task PauseAsync(Guid ownerId, Guid productId)
    {
        var product = await FindOwnedAsync(ownerId, productId);
        product.Pause();
        await db.SaveChangesAsync();
    }

    public async Task ResumeAsync(Guid ownerId, Guid productId)
    {
        var product = await FindOwnedAsync(ownerId, productId);
        product.Resume(clock.Today);
        await db.SaveChangesAsync();
    }

    public async Task<CounterSale> RegisterCounterSaleAsync(Guid ownerId, Guid productId, int quantity)
    {
        var product = await FindOwnedAsync(ownerId, productId);
        var sale = CounterSale.Register(product, quantity, clock.UtcNow, clock.Today);
        db.CounterSales.Add(sale);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("O estoque deste produto mudou enquanto você registrava a venda. Confira o disponível e tente de novo.");
        }

        return sale;
    }

    public async Task<List<CounterSale>> ListCounterSalesAsync(Guid ownerId, Guid productId)
    {
        var storeId = await StoreIdAsync(ownerId);
        return await db.CounterSales.AsNoTracking()
            .Where(s => s.ProductId == productId && s.StoreId == storeId)
            .OrderByDescending(s => s.SoldAt)
            .ToListAsync();
    }

    private static void ApplyProgressiveDiscount(Product product, ProductData data)
    {
        if (!data.ProgressiveDiscountEnabled)
        {
            product.DisableProgressiveDiscount();
            return;
        }

        if (data.MinimumPrice is not { } minimumPrice)
            throw new DomainException("Informe o preço mínimo para ligar o desconto progressivo.");

        product.EnableProgressiveDiscount(minimumPrice);
    }

    private async Task<string> SavePhotoAsync(PhotoUpload photo)
    {
        if (photo.Length == 0)
            throw new DomainException("Envie uma foto do produto.");
        if (photo.Length > MaxUploadBytes)
            throw new DomainException("A foto deve ter no máximo 10 MB.");

        ProcessedImage image;
        try
        {
            image = imageProcessor.ToWebp(photo.Content);
        }
        catch (InvalidImageException ex)
        {
            throw new DomainException(ex.Message);
        }

        try
        {
            return await imageStorage.SaveAsync(PhotoFolder, image);
        }
        catch (ImageStorageException ex)
        {
            logger.LogError(ex, "Falha ao salvar a foto do produto.");
            throw new DomainException("Não foi possível salvar a foto agora. Tente novamente em instantes.");
        }
    }

    private async Task TryDeletePhotoAsync(string photoUrl)
    {
        try
        {
            await imageStorage.DeleteAsync(photoUrl);
        }
        catch (ImageStorageException ex)
        {
            logger.LogWarning(ex, "Não foi possível apagar a foto {PhotoUrl}.", photoUrl);
        }
    }

    private async Task<Product> FindOwnedAsync(Guid ownerId, Guid productId)
    {
        var storeId = await StoreIdAsync(ownerId);
        return await db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.StoreId == storeId)
            ?? throw new DomainException("Produto não encontrado.");
    }

    private Task<Guid?> StoreIdAsync(Guid ownerId)
        => db.Stores.Where(s => s.OwnerId == ownerId).Select(s => (Guid?)s.Id).FirstOrDefaultAsync();

    public static string StatusLabel(ProductStatus status) => status switch
    {
        ProductStatus.Active => "Ativo",
        ProductStatus.Paused => "Pausado",
        ProductStatus.SoldOut => "Esgotado",
        ProductStatus.Expired => "Vencido",
        ProductStatus.Donated => "Doado",
        _ => status.ToString(),
    };

    public static string StorageLabel(StorageCondition condition) => condition switch
    {
        StorageCondition.RoomTemperature => "Ambiente",
        StorageCondition.Refrigerated => "Refrigerado",
        StorageCondition.Frozen => "Congelado",
        _ => condition.ToString(),
    };
}
