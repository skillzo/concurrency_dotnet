using backend.DTOs;

namespace backend.Interface;

public interface IRoomService
{
    Task<IReadOnlyList<RoomResponse>> GetForUserAsync(Guid userId, CancellationToken ct = default);
    Task<RoomResponse> CreateAsync(Guid userId, string name, CancellationToken ct = default);
    Task<RoomResponse> CreateDirectAsync(Guid userId, Guid otherUserId, CancellationToken ct = default);
    Task AddMemberAsync(Guid roomId, Guid requesterId, Guid userId, CancellationToken ct = default);
    Task EnsureMemberAsync(Guid roomId, Guid userId, CancellationToken ct = default);
    Task<bool> IsMemberAsync(Guid roomId, Guid userId, CancellationToken ct = default);
}
