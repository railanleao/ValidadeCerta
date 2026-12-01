using Microsoft.Extensions.Diagnostics.HealthChecks;
using ValidadeCerta.Infrastructure.Persistence;

namespace ValidadeCerta.Web.Common;

public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public const string Tag = "db";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        => await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Sem conexão com o banco de dados.");
}
