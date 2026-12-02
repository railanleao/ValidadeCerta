using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Infrastructure.Persistence;
using ValidadeCerta.Web.Common;

namespace ValidadeCerta.Web.Showcase;

public enum ShowcaseSort
{
    Distance,
    Discount,
    Expiration,
    Price,
}

public sealed record ShowcaseQuery(Point Origin, int RadiusKm, string? Category, ShowcaseSort Sort, int Page);

public sealed record OfferItem(
    Guid Id,
    string Name,
    string Category,
    string Unit,
    string PhotoUrl,
    decimal OriginalPrice,
    decimal CurrentPrice,
    DateOnly ExpirationDate,
    StorageCondition StorageCondition,
    int Available,
    Guid StoreId,
    string StoreName,
    double DistanceMeters)
{
    public int DiscountPercent => (int)Math.Round((1m - (CurrentPrice / OriginalPrice)) * 100m, MidpointRounding.AwayFromZero);
}

public sealed record OfferDetail(OfferItem Offer, Store Store);

public sealed record ShowcasePage(IReadOnlyList<OfferItem> Items, int Total, int Page, int PageCount);

public sealed class ShowcaseService(AppDbContext db, BusinessClock clock)
{
    public const int PageSize = 24;
    public const int DefaultRadiusKm = 5;

    public static readonly IReadOnlyList<int> RadiusOptions = [1, 3, 5, 10, 20];

    public DateOnly Today => clock.Today;

    public async Task<ShowcasePage> SearchAsync(ShowcaseQuery query)
    {
        var radiusMeters = query.RadiusKm * 1000.0;
        var offers = VisibleOffers(query.Origin)
            .Where(o => o.Store.Location.IsWithinDistance(query.Origin, radiusMeters));

        if (!string.IsNullOrEmpty(query.Category))
            offers = offers.Where(o => o.Product.Category == query.Category);

        var total = await offers.CountAsync();
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var page = Math.Clamp(query.Page, 1, pageCount);

        var ordered = query.Sort switch
        {
            ShowcaseSort.Discount => offers.OrderBy(o => o.Product.CurrentPrice / o.Product.OriginalPrice).ThenBy(o => o.Distance),
            ShowcaseSort.Expiration => offers.OrderBy(o => o.Product.ExpirationDate).ThenBy(o => o.Distance),
            ShowcaseSort.Price => offers.OrderBy(o => o.Product.CurrentPrice).ThenBy(o => o.Distance),
            _ => offers.OrderBy(o => o.Distance).ThenBy(o => o.Product.ExpirationDate),
        };

        var items = await Project(ordered.ThenBy(o => o.Product.Id).Skip((page - 1) * PageSize).Take(PageSize)).ToListAsync();
        return new ShowcasePage(items, total, page, pageCount);
    }

    public async Task<OfferDetail?> GetOfferAsync(Guid productId, Point origin)
    {
        var row = await VisibleOffers(origin).Where(o => o.Product.Id == productId).FirstOrDefaultAsync();
        return row is null ? null : new OfferDetail(ToItem(row), row.Store);
    }

    public Task<Store?> GetStoreAsync(Guid storeId)
        => db.Stores.AsNoTracking().Where(Store.VisibleInShowcase).FirstOrDefaultAsync(s => s.Id == storeId);

    public Task<List<OfferItem>> ListStoreOffersAsync(Guid storeId, Point origin)
        => Project(VisibleOffers(origin)
                .Where(o => o.Store.Id == storeId)
                .OrderBy(o => o.Product.ExpirationDate)
                .ThenBy(o => o.Product.Name))
            .ToListAsync();

    private IQueryable<OfferRow> VisibleOffers(Point origin)
        => db.Products.AsNoTracking()
            .Where(Product.VisibleInShowcase(clock.Today))
            .Join(
                db.Stores.AsNoTracking().Where(Store.VisibleInShowcase),
                product => product.StoreId,
                store => store.Id,
                (product, store) => new OfferRow { Product = product, Store = store, Distance = store.Location.Distance(origin) });

    private static IQueryable<OfferItem> Project(IQueryable<OfferRow> rows)
        => rows.Select(o => new OfferItem(
            o.Product.Id,
            o.Product.Name,
            o.Product.Category,
            o.Product.Unit,
            o.Product.PhotoUrl,
            o.Product.OriginalPrice,
            o.Product.CurrentPrice,
            o.Product.ExpirationDate,
            o.Product.StorageCondition,
            o.Product.Quantity - o.Product.ReservedQuantity - o.Product.PickedUpQuantity - o.Product.SoldAtCounterQuantity,
            o.Store.Id,
            o.Store.Name,
            o.Distance));

    private static OfferItem ToItem(OfferRow o) => new(
        o.Product.Id,
        o.Product.Name,
        o.Product.Category,
        o.Product.Unit,
        o.Product.PhotoUrl,
        o.Product.OriginalPrice,
        o.Product.CurrentPrice,
        o.Product.ExpirationDate,
        o.Product.StorageCondition,
        o.Product.AvailableQuantity,
        o.Store.Id,
        o.Store.Name,
        o.Distance);

    private sealed class OfferRow
    {
        public required Product Product { get; init; }

        public required Store Store { get; init; }

        public double Distance { get; init; }
    }
}
