using backend.Data;
using backend.DTOs;
using backend.Hubs;
using backend.Infrastructure;
using backend.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace backend.Background;

public class DeliveryRetryWorker : BackgroundService
{
    private readonly DeliveryRetryQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<ChatHub> _hub;
    private readonly ChatMetrics _metrics;
    private readonly ILogger<DeliveryRetryWorker> _logger;

    public DeliveryRetryWorker(
        DeliveryRetryQueue queue,
        IServiceScopeFactory scopeFactory,
        IHubContext<ChatHub> hub,
        ChatMetrics metrics,
        ILogger<DeliveryRetryWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _hub = hub;
        _metrics = metrics;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                var message = await db.Messages
                    .Include(m => m.Sender)
                    .FirstOrDefaultAsync(m => m.Id == item.MessageId, stoppingToken);

                if (message is null || message.DeliveryStatus == DeliveryStatus.Delivered)
                    continue;

                var payload = new MessageResponse(
                    message.Id,
                    message.Content,
                    message.SentAt,
                    message.UserId,
                    message.Sender.Username,
                    message.DeliveryStatus,
                    message.SequenceNumber,
                    message.ClientMessageId);

                await _hub.Clients.Group(message.RoomId.ToString())
                    .SendAsync("ReceiveMessage", payload, stoppingToken);

                _metrics.IncrementDeliveryRetries();
                _logger.LogInformation("Retried delivery for message {MessageId}", message.Id);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Delivery retry failed for {MessageId}", item.MessageId);
            }
        }
    }
}
