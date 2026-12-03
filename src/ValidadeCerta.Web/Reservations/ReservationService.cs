using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ValidadeCerta.Application.Email;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.Entities;
using ValidadeCerta.Domain.Enums;
using ValidadeCerta.Domain.ValueObjects;
using ValidadeCerta.Infrastructure.Persistence;
using ValidadeCerta.Web.Common;
using ValidadeCerta.Web.Email;
using ValidadeCerta.Web.Identity;

namespace ValidadeCerta.Web.Reservations;

public enum ReserveBlock
{
    None,
    Anonymous,
    NotConsumer,
    EmailNotConfirmed,
    Suspended,
    ActiveLimit,
}

public sealed record ReserveEligibility(ReserveBlock Block, DateTimeOffset? SuspendedUntil = null)
{
    public bool CanReserve => Block == ReserveBlock.None;
}

public sealed record ConsumerReservation(
    Reservation Reservation,
    string ProductName,
    string ProductUnit,
    string PhotoUrl,
    Guid StoreId,
    string StoreName,
    string StoreAddress);

public sealed record StoreReservation(Reservation Reservation, string ProductName, string ProductUnit, string ConsumerName)
{
    public string ConsumerFirstName => ConsumerName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? ConsumerName;
}

public sealed record StoreReservationsDay(
    Store Store,
    IReadOnlyList<StoreReservation> Active,
    IReadOnlyList<StoreReservation> PickedUp,
    IReadOnlyList<StoreReservation> Expired,
    IReadOnlyList<StoreReservation> Cancelled);

public sealed record CheckInScanStats(int Today, int Last7Days);

public sealed class ReservationService(
    AppDbContext db,
    BusinessClock clock,
    IEmailService emailService,
    SiteUrl siteUrl,
    ILogger<ReservationService> logger)
{
    public const string ConcurrencyMessage = "Outra pessoa mexeu nesta reserva ou neste produto agora há pouco. Confira e tente de novo.";

    public DateTimeOffset UtcNow => clock.UtcNow;

    public async Task<ReserveEligibility> GetEligibilityAsync(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
            return new ReserveEligibility(ReserveBlock.Anonymous);

        var userId = user.GetUserId();
        var consumer = await db.Consumers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == userId);
        if (consumer is null)
            return new ReserveEligibility(ReserveBlock.NotConsumer);
        if (!consumer.EmailConfirmed)
            return new ReserveEligibility(ReserveBlock.EmailNotConfirmed);
        if (consumer.IsSuspended(clock.UtcNow))
            return new ReserveEligibility(ReserveBlock.Suspended, consumer.SuspendedUntil);
        if (await CountActiveAsync(userId) >= Reservation.MaxActivePerConsumer)
            return new ReserveEligibility(ReserveBlock.ActiveLimit);

        return new ReserveEligibility(ReserveBlock.None);
    }

    public async Task<Reservation> ReserveAsync(Guid userId, Guid productId, int quantity)
    {
        var now = clock.UtcNow;
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new DomainException("Produto não encontrado.");
        var store = await db.Stores.FirstAsync(s => s.Id == product.StoreId);
        var consumer = await db.Consumers.FirstOrDefaultAsync(c => c.Id == userId)
            ?? throw new DomainException("Só contas de consumidor podem reservar.");

        var codesInUse = await db.Reservations
            .Where(r => r.StoreId == store.Id && r.Status == ReservationStatus.Active)
            .Select(r => r.Code)
            .ToListAsync();

        var expiresAt = Reservation.CalculateExpiration(now, store.ReservationWindowMinutes, BusinessClock.EndOfDayUtc(product.ExpirationDate));
        var reservation = Reservation.Create(
            store,
            product,
            consumer,
            quantity,
            await CountActiveAsync(userId),
            ReservationCode.Generate(codesInUse.Select(c => c.Value).ToHashSet()),
            now,
            clock.Today,
            expiresAt);

        db.Reservations.Add(reservation);
        await SaveAsync("Outra pessoa reservou este produto agora há pouco. Confira o disponível e tente de novo.");
        return reservation;
    }

    public Task<List<ConsumerReservation>> ListForConsumerAsync(Guid userId)
        => (from r in db.Reservations.AsNoTracking()
            where r.ConsumerId == userId
            join p in db.Products.AsNoTracking() on r.ProductId equals p.Id
            join s in db.Stores.AsNoTracking() on r.StoreId equals s.Id
            orderby r.CreatedAt descending
            select new ConsumerReservation(r, p.Name, p.Unit, p.PhotoUrl, s.Id, s.Name, s.Address))
            .Take(50)
            .ToListAsync();

    public async Task CancelByConsumerAsync(Guid userId, Guid reservationId)
    {
        var reservation = await db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId && r.ConsumerId == userId)
            ?? throw new DomainException("Reserva não encontrada.");
        var product = await db.Products.FirstAsync(p => p.Id == reservation.ProductId);

        reservation.CancelByConsumer(product, clock.UtcNow);
        await SaveAsync(ConcurrencyMessage);
    }

    public Task<Store?> FindStoreByCheckInTokenAsync(string token)
        => string.IsNullOrWhiteSpace(token) || token.Length > Store.CheckInTokenLength
            ? Task.FromResult<Store?>(null)
            : db.Stores.AsNoTracking().Where(Store.VisibleInShowcase).FirstOrDefaultAsync(s => s.CheckInToken == token);

    public async Task<List<ConsumerReservation>> ListPickableAsync(Guid userId, Guid storeId)
    {
        var earliestExpiration = clock.UtcNow - Reservation.PickupTolerance;
        return await (from r in db.Reservations.AsNoTracking()
                      where r.ConsumerId == userId
                          && r.StoreId == storeId
                          && r.Status == ReservationStatus.Active
                          && r.ExpiresAt >= earliestExpiration
                      join p in db.Products.AsNoTracking() on r.ProductId equals p.Id
                      join s in db.Stores.AsNoTracking() on r.StoreId equals s.Id
                      orderby r.ExpiresAt
                      select new ConsumerReservation(r, p.Name, p.Unit, p.PhotoUrl, s.Id, s.Name, s.Address))
            .ToListAsync();
    }

    public async Task<int> ConfirmByQrAsync(string token, Guid userId, Guid? reservationId)
    {
        var store = await FindStoreByCheckInTokenAsync(token)
            ?? throw new DomainException("Este QR Code não é mais válido. Peça à loja o cartaz atualizado.");

        var now = clock.UtcNow;
        var reservations = (await db.Reservations
                .Where(r => r.ConsumerId == userId && r.StoreId == store.Id && r.Status == ReservationStatus.Active)
                .Where(r => reservationId == null || r.Id == reservationId)
                .ToListAsync())
            .Where(r => r.CanBePickedUp(now))
            .ToList();

        if (reservations.Count == 0)
            return 0;

        var productIds = reservations.Select(r => r.ProductId).Distinct().ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        foreach (var reservation in reservations)
            reservation.ConfirmPickupByQr(products[reservation.ProductId], userId, now);

        await SaveAsync(ConcurrencyMessage);
        logger.LogInformation("Retirada de {Count} reserva(s) confirmada pelo QR na loja {StoreId}.", reservations.Count, store.Id);
        return reservations.Count;
    }

    public async Task RecordScanAsync(Guid storeId)
    {
        var hour = CheckInScanCount.HourOf(clock.UtcNow);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO check_in_scan_counts (store_id, hour, count) VALUES ({storeId}, {hour}, 1)
                ON CONFLICT (store_id, hour) DO UPDATE SET count = check_in_scan_counts.count + 1
                """);
        }
        catch (Exception ex) when (ex is DbUpdateException or NpgsqlException)
        {
            logger.LogWarning(ex, "Não foi possível contar o escaneamento da loja {StoreId}.", storeId);
        }
    }

    public async Task<StoreReservationsDay?> ListForStoreAsync(Guid ownerId)
    {
        var store = await db.Stores.AsNoTracking().FirstOrDefaultAsync(s => s.OwnerId == ownerId);
        if (store is null)
            return null;

        var now = clock.UtcNow;
        var startOfToday = clock.StartOfTodayUtc;
        var since = startOfToday < now - Reservation.UndoPickupWindow ? startOfToday : now - Reservation.UndoPickupWindow;

        var rows = await (from r in db.Reservations.AsNoTracking()
                          where r.StoreId == store.Id
                              && (r.Status == ReservationStatus.Active
                                  || r.PickedUpAt >= since
                                  || r.ExpiredAt >= startOfToday
                                  || r.CancelledAt >= startOfToday)
                          join p in db.Products.AsNoTracking() on r.ProductId equals p.Id
                          join c in db.Consumers.AsNoTracking() on r.ConsumerId equals c.Id
                          select new StoreReservation(r, p.Name, p.Unit, c.Name))
            .ToListAsync();

        return new StoreReservationsDay(
            store,
            [.. rows.Where(r => r.Reservation.Status == ReservationStatus.Active).OrderBy(r => r.Reservation.ExpiresAt)],
            [.. rows.Where(r => r.Reservation.Status == ReservationStatus.PickedUp).OrderByDescending(r => r.Reservation.PickedUpAt)],
            [.. rows.Where(r => r.Reservation.Status == ReservationStatus.Expired).OrderByDescending(r => r.Reservation.ExpiredAt)],
            [.. rows.Where(r => r.Reservation.Status == ReservationStatus.Cancelled).OrderByDescending(r => r.Reservation.CancelledAt)]);
    }

    public async Task<Reservation> ValidateCodeAsync(Guid ownerId, string code)
    {
        var storeId = await OwnedStoreIdAsync(ownerId);
        var reservationCode = new ReservationCode((code ?? string.Empty).Trim());

        var reservation = await db.Reservations
                .FirstOrDefaultAsync(r => r.StoreId == storeId && r.Status == ReservationStatus.Active && r.Code == reservationCode)
            ?? throw new DomainException("Nenhuma reserva ativa com este código.");
        var product = await db.Products.FirstAsync(p => p.Id == reservation.ProductId);

        reservation.ConfirmPickupByCode(product, reservationCode, ownerId, clock.UtcNow);
        await SaveAsync(ConcurrencyMessage);
        return reservation;
    }

    public async Task UndoPickupAsync(Guid ownerId, Guid reservationId)
    {
        var (reservation, product) = await FindForStoreAsync(ownerId, reservationId);

        reservation.UndoPickup(product, clock.UtcNow);
        await SaveAsync(ConcurrencyMessage);
        logger.LogInformation("Lojista {OwnerId} desfez a retirada da reserva {ReservationId}.", ownerId, reservationId);
    }

    public async Task CancelByStoreAsync(Guid ownerId, Guid reservationId, string reason)
    {
        var (reservation, product) = await FindForStoreAsync(ownerId, reservationId);

        reservation.CancelByStore(product, reason, clock.UtcNow);
        await SaveAsync(ConcurrencyMessage);

        var store = await db.Stores.AsNoTracking().FirstAsync(s => s.Id == reservation.StoreId);
        var consumer = await db.Consumers.AsNoTracking().FirstAsync(c => c.Id == reservation.ConsumerId);
        await TrySendAsync(EmailTemplates.ReservationCancelledByStore(
            consumer.Email, consumer.Name, product.Name, store.Name, reservation.CancellationReason!, siteUrl.BaseUrl));
    }

    public async Task<CheckInScanStats> GetScanStatsAsync(Guid storeId)
    {
        var startOfToday = clock.StartOfTodayUtc;
        var weekStart = BusinessClock.StartOfDayUtc(clock.Today.AddDays(-6));
        var rows = await db.CheckInScanCounts.AsNoTracking()
            .Where(s => s.StoreId == storeId && s.Hour >= weekStart)
            .Select(s => new { s.Hour, s.Count })
            .ToListAsync();

        return new CheckInScanStats(rows.Where(r => r.Hour >= startOfToday).Sum(r => r.Count), rows.Sum(r => r.Count));
    }

    public async Task RotateCheckInTokenAsync(Guid ownerId)
    {
        var store = await db.Stores.FirstOrDefaultAsync(s => s.OwnerId == ownerId)
            ?? throw new DomainException("Cadastre sua loja primeiro.");

        store.RotateCheckInToken();
        await db.SaveChangesAsync();
        logger.LogInformation("Loja {StoreId} gerou um novo QR do balcão.", store.Id);
    }

    public async Task<int> ExpireDueAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var limit = now - Reservation.PickupTolerance;
        var due = await db.Reservations
            .Where(r => r.Status == ReservationStatus.Active && r.ExpiresAt < limit)
            .OrderBy(r => r.ExpiresAt)
            .Select(r => r.Id)
            .Take(200)
            .ToListAsync(cancellationToken);

        var expired = 0;
        var noShowConsumers = new HashSet<Guid>();
        foreach (var id in due)
        {
            db.ChangeTracker.Clear();
            var reservation = await db.Reservations.FirstAsync(r => r.Id == id, cancellationToken);
            var product = await db.Products.FirstAsync(p => p.Id == reservation.ProductId, cancellationToken);

            if (!reservation.ExpireIfDue(product, now))
                continue;

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                expired++;
                noShowConsumers.Add(reservation.ConsumerId);
            }
            catch (DbUpdateConcurrencyException)
            {
                logger.LogInformation("Reserva {ReservationId} mudou durante a expiração; nova tentativa no próximo ciclo.", id);
            }
        }

        foreach (var consumerId in noShowConsumers)
            await ApplyNoShowPolicyAsync(consumerId, now, cancellationToken);

        db.ChangeTracker.Clear();
        return expired;
    }

    public async Task<int> SendRemindersAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var horizon = now + Reservation.ReminderLead;
        var candidates = await db.Reservations
            .Where(r => r.Status == ReservationStatus.Active && r.ReminderSentAt == null && r.ExpiresAt > now && r.ExpiresAt <= horizon)
            .Select(r => r.Id)
            .Take(200)
            .ToListAsync(cancellationToken);

        var sent = 0;
        foreach (var id in candidates)
        {
            db.ChangeTracker.Clear();
            var reservation = await db.Reservations.FirstAsync(r => r.Id == id, cancellationToken);
            if (!reservation.IsReminderDue(now))
                continue;

            reservation.MarkReminderSent(now);
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                continue;
            }

            var product = await db.Products.AsNoTracking().FirstAsync(p => p.Id == reservation.ProductId, cancellationToken);
            var store = await db.Stores.AsNoTracking().FirstAsync(s => s.Id == reservation.StoreId, cancellationToken);
            var consumer = await db.Consumers.AsNoTracking().FirstAsync(c => c.Id == reservation.ConsumerId, cancellationToken);

            if (await TrySendAsync(EmailTemplates.ReservationReminder(
                    consumer.Email,
                    consumer.Name,
                    product.Name,
                    reservation.Quantity,
                    store.Name,
                    store.Address,
                    BusinessClock.ToLocal(reservation.ExpiresAt),
                    reservation.Code.Value,
                    siteUrl.To(MyReservationsPath))))
            {
                sent++;
            }
        }

        db.ChangeTracker.Clear();
        return sent;
    }

    public const string MyReservationsPath = "reservas";

    public static string CheckInPath(string token) => $"q/{token}";

    public static string StatusLabel(ReservationStatus status) => status switch
    {
        ReservationStatus.Active => "Ativa",
        ReservationStatus.PickedUp => "Retirada",
        ReservationStatus.Expired => "Expirada",
        ReservationStatus.Cancelled => "Cancelada",
        _ => status.ToString(),
    };

    public static string PickupMethodLabel(PickupMethod? method) => method switch
    {
        PickupMethod.StoreQr => "QR do balcão",
        PickupMethod.StoreCode => "código",
        _ => "-",
    };

    private async Task ApplyNoShowPolicyAsync(Guid consumerId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        var windowStart = now - Consumer.NoShowWindow;
        var noShows = await db.Reservations.CountAsync(
            r => r.ConsumerId == consumerId && r.CountsAsNoShow && r.ExpiredAt >= windowStart,
            cancellationToken);

        var consumer = await db.Consumers.FirstOrDefaultAsync(c => c.Id == consumerId, cancellationToken);
        if (consumer is null || !consumer.ApplyNoShowPolicy(noShows, now))
            return;

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Consumidor {ConsumerId} bloqueado para novas reservas até {Until} por não comparecimento.", consumerId, consumer.SuspendedUntil);
    }

    private Task<int> CountActiveAsync(Guid userId)
        => db.Reservations.CountAsync(r => r.ConsumerId == userId && r.Status == ReservationStatus.Active);

    private async Task<Guid> OwnedStoreIdAsync(Guid ownerId)
        => await db.Stores.Where(s => s.OwnerId == ownerId).Select(s => (Guid?)s.Id).FirstOrDefaultAsync()
            ?? throw new DomainException("Cadastre sua loja primeiro.");

    private async Task<(Reservation Reservation, Product Product)> FindForStoreAsync(Guid ownerId, Guid reservationId)
    {
        var storeId = await OwnedStoreIdAsync(ownerId);
        var reservation = await db.Reservations.FirstOrDefaultAsync(r => r.Id == reservationId && r.StoreId == storeId)
            ?? throw new DomainException("Reserva não encontrada.");
        var product = await db.Products.FirstAsync(p => p.Id == reservation.ProductId);
        return (reservation, product);
    }

    private async Task SaveAsync(string concurrencyMessage)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw new DomainException(concurrencyMessage);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            throw new DomainException("Não foi possível concluir agora. Tente de novo.");
        }
    }

    private async Task<bool> TrySendAsync(EmailMessage message)
    {
        try
        {
            await emailService.SendAsync(message);
            return true;
        }
        catch (EmailDeliveryException ex)
        {
            logger.LogWarning(ex, "E-mail de reserva não enviado.");
            return false;
        }
    }
}
