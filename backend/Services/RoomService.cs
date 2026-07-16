using backend.Data;
using backend.DTOs;
using backend.Exceptions;
using backend.Interface;
using backend.Models;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class RoomService : IRoomService
{
    private readonly AppDbContext _db;

    public RoomService(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<RoomResponse>> GetForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var rooms = await _db.RoomMembers
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .Select(m => m.Room)
            .OrderByDescending(r => r.Messages.Max(msg => (DateTime?)msg.SentAt) ?? r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Type,
                Last = r.Messages
                    .OrderByDescending(m => m.SentAt)
                    .ThenByDescending(m => m.SequenceNumber)
                    .Select(m => new MessagePreview(
                        m.Id,
                        m.Content,
                        m.SentAt,
                        m.UserId,
                        m.Sender.Username))
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        return rooms
            .Select(r => new RoomResponse(r.Id, r.Name, r.Type, r.Last))
            .ToList();
    }

    public async Task<RoomResponse> CreateAsync(Guid userId, string name, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var room = new Room
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Type = RoomType.Group,
            CreatedByUserId = userId,
            CreatedAt = now
        };

        _db.Rooms.Add(room);
        _db.RoomMembers.Add(new RoomMember
        {
            RoomId = room.Id,
            UserId = userId,
            JoinedAt = now
        });

        await _db.SaveChangesAsync(ct);
        return new RoomResponse(room.Id, room.Name, room.Type, null);
    }

    public async Task<RoomResponse> CreateDirectAsync(Guid userId, Guid otherUserId, CancellationToken ct = default)
    {
        if (userId == otherUserId)
            throw new ConflictException("Cannot create a direct room with yourself.");

        var otherExists = await _db.Users.AnyAsync(u => u.Id == otherUserId, ct);
        if (!otherExists)
            throw new NotFoundException("User not found.");

        var existing = await _db.Rooms
            .AsNoTracking()
            .Where(r => r.Type == RoomType.Direct)
            .Where(r => r.Members.Any(m => m.UserId == userId))
            .Where(r => r.Members.Any(m => m.UserId == otherUserId))
            .Where(r => r.Members.Count() == 2)
            .Select(r => new
            {
                r.Id,
                r.Name,
                r.Type,
                Last = r.Messages
                    .OrderByDescending(m => m.SentAt)
                    .ThenByDescending(m => m.SequenceNumber)
                    .Select(m => new MessagePreview(
                        m.Id,
                        m.Content,
                        m.SentAt,
                        m.UserId,
                        m.Sender.Username))
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(ct);

        if (existing is not null)
            return new RoomResponse(existing.Id, existing.Name, existing.Type, existing.Last);

        var other = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == otherUserId, ct);
        var me = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == userId, ct);
        var now = DateTime.UtcNow;
        var room = new Room
        {
            Id = Guid.NewGuid(),
            Name = $"{me.Username}, {other.Username}",
            Type = RoomType.Direct,
            CreatedByUserId = userId,
            CreatedAt = now
        };

        _db.Rooms.Add(room);
        _db.RoomMembers.AddRange(
            new RoomMember { RoomId = room.Id, UserId = userId, JoinedAt = now },
            new RoomMember { RoomId = room.Id, UserId = otherUserId, JoinedAt = now });

        await _db.SaveChangesAsync(ct);
        return new RoomResponse(room.Id, room.Name, room.Type, null);
    }

    public async Task AddMemberAsync(Guid roomId, Guid requesterId, Guid userId, CancellationToken ct = default)
    {
        var room = await _db.Rooms.FirstOrDefaultAsync(r => r.Id == roomId, ct)
            ?? throw new NotFoundException("Room not found.");

        if (room.Type == RoomType.Direct)
            throw new ConflictException("Cannot add members to a direct room.");

        if (!await IsMemberAsync(roomId, requesterId, ct))
            throw new ForbiddenException("Only members can add users to the room.");

        var userExists = await _db.Users.AnyAsync(u => u.Id == userId, ct);
        if (!userExists)
            throw new NotFoundException("User not found.");

        if (await IsMemberAsync(roomId, userId, ct))
            throw new ConflictException("User is already a member.");

        _db.RoomMembers.Add(new RoomMember
        {
            RoomId = roomId,
            UserId = userId,
            JoinedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
    }

    public async Task EnsureMemberAsync(Guid roomId, Guid userId, CancellationToken ct = default)
    {
        if (!await IsMemberAsync(roomId, userId, ct))
            throw new ForbiddenException("Not a room member.");
    }

    public async Task<bool> IsMemberAsync(Guid roomId, Guid userId, CancellationToken ct = default) =>
        await _db.RoomMembers.AnyAsync(m => m.RoomId == roomId && m.UserId == userId, ct);
}
