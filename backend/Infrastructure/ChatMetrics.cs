namespace backend.Infrastructure;

public class ChatMetrics
{
    private long _messagesSent;
    private long _activeConnections;
    private long _deliveryRetries;

    public void IncrementMessagesSent() => Interlocked.Increment(ref _messagesSent);
    public void IncrementConnections() => Interlocked.Increment(ref _activeConnections);
    public void DecrementConnections() => Interlocked.Decrement(ref _activeConnections);
    public void IncrementDeliveryRetries() => Interlocked.Increment(ref _deliveryRetries);

    public object Snapshot() => new
    {
        messagesSent = Interlocked.Read(ref _messagesSent),
        activeConnections = Interlocked.Read(ref _activeConnections),
        deliveryRetries = Interlocked.Read(ref _deliveryRetries)
    };
}
