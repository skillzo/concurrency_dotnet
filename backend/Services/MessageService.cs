using backend.Common;
using backend.Data;
using backend.DTOs;
using backend.Exceptions;
using backend.Interface;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class MessageService : IMessageService
{
    private readonly AppDbContext _db;

    public MessageService(AppDbContext db) => _db = db;

    public async Task<CursorPagedResult<MessageResponse>> GetRoomHistoryAsync(
        Guid roomId,
        DateTime? before,
        int limit,
        CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 100);

        var roomExists = await _db.Rooms.AnyAsync(r => r.Id == roomId, ct);
        if (!roomExists)
            throw new NotFoundException("Room not found.");

        var query = _db.Messages
            .AsNoTracking()
            .Where(m => m.RoomId == roomId);

        if (before.HasValue)
            query = query.Where(m => m.SentAt < before.Value);

        var rows = await query
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.Id)
            .Take(limit + 1)
            .Select(m => new MessageResponse(
                m.Id,
                m.Content,
                m.SentAt,
                m.UserId,
                m.Sender.Username))
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var page = hasMore ? rows.Take(limit).ToList() : rows;
        var nextCursor = hasMore ? page[^1].SentAt : (DateTime?)null;

        return CursorPagedResult<MessageResponse>.Create(page, hasMore, nextCursor);
    }
}
