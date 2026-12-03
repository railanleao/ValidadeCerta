namespace ValidadeCerta.Web.Reservations;

public sealed class ReservationMaintenanceService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<ReservationMaintenanceService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Reservations:MaintenanceEnabled", true))
            return;

        using var timer = new PeriodicTimer(Interval);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var reservations = scope.ServiceProvider.GetRequiredService<ReservationService>();

            var expired = await reservations.ExpireDueAsync(cancellationToken);
            var reminded = await reservations.SendRemindersAsync(cancellationToken);

            if (expired > 0 || reminded > 0)
                logger.LogInformation("Reservas: {Expired} expirada(s), {Reminded} lembrete(s) enviado(s).", expired, reminded);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha na manutenção das reservas.");
        }
    }
}
