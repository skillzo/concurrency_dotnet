using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace backend.Infrastructure;

public class SignalRHealthCheck : IHealthCheck
{
    private readonly ChatMetrics _metrics;

    public SignalRHealthCheck(ChatMetrics metrics) => _metrics = metrics;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var snapshot = _metrics.Snapshot();
        return Task.FromResult(HealthCheckResult.Healthy("SignalR hub mapped.", new Dictionary<string, object>
        {
            ["metrics"] = snapshot
        }));
    }
}
