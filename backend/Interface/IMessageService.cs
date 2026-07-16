using backend.Common;
using backend.DTOs;

namespace backend.Interface;

public interface IMessageService
{
    Task<CursorPagedResult<MessageResponse>> GetRoomHistoryAsync(
        Guid roomId,
        Guid userId,
        DateTime? before,
        int limit,
        CancellationToken ct = default);

    Task<IReadOnlyList<MessageResponse>> GetMessagesSinceAsync(
        Guid roomId,
        Guid userId,
        long? afterSequence,
        DateTime? after,
        int limit,
        CancellationToken ct = default);

    Task<MessageResponse> SendAsync(
        Guid roomId,
        Guid senderId,
        string content,
        Guid clientMessageId,
        CancellationToken ct = default);

    Task BroadcastAsync(Guid roomId, MessageResponse message, CancellationToken ct = default);
}
