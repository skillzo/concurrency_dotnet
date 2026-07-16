using backend.Interface;

namespace backend.Background;

public class PresenceExpiryWorker : BackgroundService
{
    private readonly IPresenceService _presence;
    private readonly ILogger<PresenceExpiryWorker> _logger;

    public PresenceExpiryWorker(IPresenceService presence, ILogger<PresenceExpiryWorker> logger)
    {
        _presence = presence;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _presence.RefreshTtlAsync(stoppingToken);
                _logger.LogDebug("Presence TTL refresh complete");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Presence TTL refresh failed");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }
}
