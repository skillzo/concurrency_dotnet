using backend.Common;
using backend.DTOs;

namespace backend.Interface;

public interface IMessageService
{
    Task<CursorPagedResult<MessageResponse>> GetRoomHistoryAsync(
        Guid roomId,
        DateTime? before,
        int limit,
        CancellationToken ct = default);
}
