using backend.DTOs;

namespace backend.Interface;

public interface IRoomService
{
    Task<IReadOnlyList<RoomResponse>> GetAllAsync(CancellationToken ct = default);
    Task<RoomResponse> CreateAsync(string name, CancellationToken ct = default);
}
