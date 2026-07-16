using System.Threading.Channels;

namespace backend.Background;

public class DeliveryRetryQueue
{
    private readonly Channel<DeliveryRetryItem> _channel =
        Channel.CreateUnbounded<DeliveryRetryItem>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask EnqueueAsync(DeliveryRetryItem item, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(item, ct);

    public IAsyncEnumerable<DeliveryRetryItem> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}
