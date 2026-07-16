using backend.Models;

namespace backend.DTOs;

public record MessageDeliveredPayload(Guid MessageId, Guid RoomId, DateTime DeliveredAt);

public record MessageReadPayload(Guid RoomId, Guid UserId, Guid MessageId, DateTime ReadAt);

public record MessageResponse(
    Guid Id,
    string Content,
    DateTime SentAt,
    Guid SenderId,
    string SenderUsername,
    DeliveryStatus DeliveryStatus,
    long SequenceNumber,
    Guid ClientMessageId);

public record SendMessageRequest(Guid RoomId, string Content, Guid ClientMessageId);
