using Microsoft.EntityFrameworkCore;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Web.Stores;

public sealed record StoreData(
    string Name,
    string Type,
    string Address,
    double Latitude,
    double Longitude,
    string WhatsApp,
    string OpeningHours,
    string Document,
    int ReservationWindowMinutes);

public sealed class StoreService(AppDbContext db, ILogger<StoreService> logger)
{
    public static readonly IReadOnlyList<string> Types =
        ["Mercadinho", "Supermercado", "Padaria", "Hortifrúti", "Açougue", "Peixaria", "Laticínios", "Outro"];

    public static readonly IReadOnlyList<int> ReservationWindows = [30, 60, 90, 120, 180, 240, 360, 480, 720, 1440];

    public Task<Store?> GetByOwnerAsync(Guid ownerId)
        => db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.OwnerId == ownerId);

    public Task<Store?> GetAsync(Guid id)
        => db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);

    public Task<List<Store>> ListByStatusAsync(StoreStatus status)
        => db.Stores.AsNoTracking().Where(s => s.Status == status).OrderBy(s => s.Name).ToListAsync();

    public Task<List<Store>> ListVisibleInShowcaseAsync()
        => db.Stores.AsNoTracking().Where(Store.VisibleInShowcase).OrderBy(s => s.Name).ToListAsync();

    public async Task<Dictionary<StoreStatus, int>> CountByStatusAsync()
        => await db.Stores.GroupBy(s => s.Status).ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<Store> SaveForOwnerAsync(Guid ownerId, StoreData data)
    {
        var location = Store.CreateLocation(data.Latitude, data.Longitude);
        var store = await db.Stores.FirstOrDefaultAsync(s => s.OwnerId == ownerId);

        if (store is null)
        {
            store = new Store(ownerId, data.Name, data.Type, data.Address, location, data.WhatsApp, data.OpeningHours, data.Document);
            db.Stores.Add(store);
        }
        else
        {
            store.UpdateDetails(data.Name, data.Type, data.WhatsApp, data.OpeningHours, data.Document);
            store.ChangeAddress(data.Address, location);
        }

        store.SetReservationWindow(data.ReservationWindowMinutes);
        await db.SaveChangesAsync();
        return store;
    }

    public async Task ApproveAsync(Guid storeId, Guid adminId)
    {
        var store = await FindAsync(storeId);
        store.Approve();
        await db.SaveChangesAsync();
        logger.LogInformation("Admin {AdminId} aprovou a loja {StoreId}.", adminId, storeId);
    }

    public async Task RejectAsync(Guid storeId, Guid adminId, string reason)
    {
        var store = await FindAsync(storeId);
        store.Reject(reason);
        await db.SaveChangesAsync();
        logger.LogInformation("Admin {AdminId} recusou a loja {StoreId}. Motivo: {Reason}", adminId, storeId, reason);
    }

    private async Task<Store> FindAsync(Guid storeId)
        => await db.Stores.FirstOrDefaultAsync(s => s.Id == storeId)
            ?? throw new DomainException("Loja não encontrada.");

    public static string StatusLabel(StoreStatus status) => status switch
    {
        StoreStatus.PendingApproval => "Aguardando aprovação",
        StoreStatus.Approved => "Aprovada",
        StoreStatus.Rejected => "Recusada",
        StoreStatus.Suspended => "Suspensa",
        StoreStatus.Inactive => "Inativa",
        _ => status.ToString(),
    };

    public static string WindowLabel(int minutes) => minutes switch
    {
        < 60 => $"{minutes} minutos",
        60 => "1 hora",
        _ when minutes % 60 == 0 => $"{minutes / 60} horas",
        _ => $"{minutes / 60}h{minutes % 60:00}",
    };

    public static string FormatDocument(string digits) => digits.Length switch
    {
        11 => $"{digits[..3]}.{digits[3..6]}.{digits[6..9]}-{digits[9..]}",
        14 => $"{digits[..2]}.{digits[2..5]}.{digits[5..8]}/{digits[8..12]}-{digits[12..]}",
        _ => digits,
    };

    public static string FormatPhone(string digits) => digits.Length switch
    {
        11 => $"({digits[..2]}) {digits[2..7]}-{digits[7..]}",
        10 => $"({digits[..2]}) {digits[2..6]}-{digits[6..]}",
        _ => digits,
    };
}
