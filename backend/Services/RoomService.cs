using backend.Data;
using backend.DTOs;
using backend.Interface;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class RoomService : IRoomService
{
    private readonly AppDbContext _db;

    public RoomService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<RoomResponse>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoomResponse(r.Id, r.Name))
            .ToListAsync(ct);

    public async Task<RoomResponse> CreateAsync(string name, CancellationToken ct = default)
    {
        var room = new Room { Id = Guid.NewGuid(), Name = name };
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync(ct);
        return new RoomResponse(room.Id, room.Name);
    }
}
