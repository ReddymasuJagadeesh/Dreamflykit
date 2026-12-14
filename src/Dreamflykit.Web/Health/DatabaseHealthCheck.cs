using Dreamflykit.Application.Health;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Dreamflykit.Web.Health;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly IDatabaseHealthProbe _probe;

    public DatabaseHealthCheck(IDatabaseHealthProbe probe)
    {
        _probe = probe;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _probe.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database connection successful.")
                : HealthCheckResult.Unhealthy("Cannot connect to PostgreSQL database.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database health probe encountered an exception.", ex);
        }
    }
}
