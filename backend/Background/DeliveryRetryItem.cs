namespace backend.Background;

public record DeliveryRetryItem(Guid MessageId, Guid RoomId, Guid SenderId, DateTime EnqueuedAt);
