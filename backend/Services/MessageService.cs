using backend.Background;
using backend.Common;
using backend.Data;
using backend.DTOs;
using backend.Exceptions;
using backend.Hubs;
using backend.Infrastructure;
using backend.Interface;
using backend.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace backend.Services;

public class MessageService : IMessageService
{
    private readonly AppDbContext _db;
    private readonly IRoomService _rooms;
    private readonly IHubContext<ChatHub> _hub;
    private readonly DeliveryRetryQueue _retryQueue;
    private readonly ChatMetrics _metrics;

    public MessageService(
        AppDbContext db,
        IRoomService rooms,
        IHubContext<ChatHub> hub,
        DeliveryRetryQueue retryQueue,
        ChatMetrics metrics)
    {
        _db = db;
        _rooms = rooms;
        _hub = hub;
        _retryQueue = retryQueue;
        _metrics = metrics;
    }

    public async Task<CursorPagedResult<MessageResponse>> GetRoomHistoryAsync(
        Guid roomId,
        Guid userId,
        DateTime? before,
        int limit,
        CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 100);
        await EnsureRoomAndMemberAsync(roomId, userId, ct);

        var query = _db.Messages.AsNoTracking().Where(m => m.RoomId == roomId);

        if (before.HasValue)
            query = query.Where(m => m.SentAt < before.Value);

        var rows = await query
            .OrderByDescending(m => m.SentAt)
            .ThenByDescending(m => m.SequenceNumber)
            .Take(limit + 1)
            .Select(ToResponseExpression())
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var page = hasMore ? rows.Take(limit).ToList() : rows;
        var nextCursor = hasMore ? page[^1].SentAt : (DateTime?)null;

        return CursorPagedResult<MessageResponse>.Create(page, hasMore, nextCursor);
    }

    public async Task<IReadOnlyList<MessageResponse>> GetMessagesSinceAsync(
        Guid roomId,
        Guid userId,
        long? afterSequence,
        DateTime? after,
        int limit,
        CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 200);
        await EnsureRoomAndMemberAsync(roomId, userId, ct);

        var query = _db.Messages.AsNoTracking().Where(m => m.RoomId == roomId);

        if (afterSequence.HasValue)
            query = query.Where(m => m.SequenceNumber > afterSequence.Value);
        else if (after.HasValue)
            query = query.Where(m => m.SentAt > after.Value);
        else
            throw new ConflictException("Provide afterSequence or after.");

        return await query
            .OrderBy(m => m.SequenceNumber)
            .Take(limit)
            .Select(ToResponseExpression())
            .ToListAsync(ct);
    }

    public async Task<MessageResponse> SendAsync(
        Guid roomId,
        Guid senderId,
        string content,
        Guid clientMessageId,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(content))
            throw new ConflictException("Message cannot be empty.");

        content = content.Trim();
        if (content.Length > 4000)
            throw new ConflictException("Message too long.");

        await EnsureRoomAndMemberAsync(roomId, senderId, ct);

        var existing = await _db.Messages
            .AsNoTracking()
            .Where(m => m.UserId == senderId && m.ClientMessageId == clientMessageId)
            .Select(ToResponseExpression())
            .FirstOrDefaultAsync(ct);

        if (existing is not null)
            return existing;

        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var room = await _db.Rooms.FirstAsync(r => r.Id == roomId, ct);
        room.LastSequenceNumber += 1;
        var sequence = room.LastSequenceNumber;

        var sender = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == senderId, ct);

        var message = new Message
        {
            Id = Guid.NewGuid(),
            RoomId = roomId,
            UserId = senderId,
            ClientMessageId = clientMessageId,
            SequenceNumber = sequence,
            Content = content,
            SentAt = DateTime.UtcNow,
            DeliveryStatus = DeliveryStatus.Sent
        };

        _db.Messages.Add(message);
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        var payload = new MessageResponse(
            message.Id,
            message.Content,
            message.SentAt,
            sender.Id,
            sender.Username,
            message.DeliveryStatus,
            message.SequenceNumber,
            message.ClientMessageId);

        _metrics.IncrementMessagesSent();
        await BroadcastAsync(roomId, payload, ct);
        await _retryQueue.EnqueueAsync(
            new DeliveryRetryItem(message.Id, roomId, senderId, DateTime.UtcNow), ct);

        return payload;
    }

    public async Task BroadcastAsync(Guid roomId, MessageResponse message, CancellationToken ct = default)
    {
        await _hub.Clients.Group(roomId.ToString()).SendAsync("ReceiveMessage", message, ct);
    }

    private async Task EnsureRoomAndMemberAsync(Guid roomId, Guid userId, CancellationToken ct)
    {
        var exists = await _db.Rooms.AnyAsync(r => r.Id == roomId, ct);
        if (!exists)
            throw new NotFoundException("Room not found.");

        await _rooms.EnsureMemberAsync(roomId, userId, ct);
    }

    private static System.Linq.Expressions.Expression<Func<Message, MessageResponse>> ToResponseExpression() =>
        m => new MessageResponse(
            m.Id,
            m.Content,
            m.SentAt,
            m.UserId,
            m.Sender.Username,
            m.DeliveryStatus,
            m.SequenceNumber,
            m.ClientMessageId);
}
