using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using backend.Data;
using backend.DTOs;
using backend.Infrastructure;
using backend.Interface;
using backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace backend.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private const string UserIdItemKey = "UserId";

    private readonly AppDbContext _db;
    private readonly IMessageService _messages;
    private readonly IRoomService _rooms;
    private readonly IPresenceService _presence;
    private readonly IRateLimiter _rateLimiter;
    private readonly ChatMetrics _metrics;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        AppDbContext db,
        IMessageService messages,
        IRoomService rooms,
        IPresenceService presence,
        IRateLimiter rateLimiter,
        ChatMetrics metrics,
        ILogger<ChatHub> logger)
    {
        _db = db;
        _messages = messages;
        _rooms = rooms;
        _presence = presence;
        _rateLimiter = rateLimiter;
        _metrics = metrics;
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = GetUserId();
        Context.Items[UserIdItemKey] = userId;

        await _presence.AddConnectionAsync(userId, Context.ConnectionId);
        _metrics.IncrementConnections();
        _logger.LogInformation("User {UserId} connected ({ConnectionId})", userId, Context.ConnectionId);

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (TryGetUserId(out var userId))
        {
            await _presence.RemoveConnectionAsync(userId, Context.ConnectionId);
            _metrics.DecrementConnections();
            _logger.LogInformation("User {UserId} disconnected ({ConnectionId})", userId, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinRoom(Guid roomId)
    {
        var userId = GetUserId();
        if (!await _rooms.IsMemberAsync(roomId, userId))
            throw new HubException("Not a room member.");

        await Groups.AddToGroupAsync(Context.ConnectionId, roomId.ToString());
    }

    public async Task SendMessage(Guid roomId, string content, Guid clientMessageId)
    {
        var userId = GetUserId();

        if (!await _rateLimiter.IsAllowedAsync(userId))
            throw new HubException("Rate limit exceeded. Slow down.");

        try
        {
            await _messages.SendAsync(roomId, userId, content, clientMessageId);
        }
        catch (Exception ex) when (ex is not HubException)
        {
            throw new HubException(ex.Message);
        }
    }

    public async Task AckDelivered(Guid messageId)
    {
        var userId = GetUserId();

        var message = await _db.Messages.FirstOrDefaultAsync(m => m.Id == messageId)
            ?? throw new HubException("Message not found.");

        if (!await _rooms.IsMemberAsync(message.RoomId, userId))
            throw new HubException("Not a room member.");

        if (message.UserId == userId)
            throw new HubException("Cannot acknowledge your own message.");

        if (message.DeliveryStatus == DeliveryStatus.Delivered)
            return;

        message.DeliveryStatus = DeliveryStatus.Delivered;
        message.DeliveredAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var payload = new MessageDeliveredPayload(message.Id, message.RoomId, message.DeliveredAt.Value);
        await Clients.Group(message.RoomId.ToString()).SendAsync("MessageDelivered", payload);
    }

    public async Task AckRead(Guid roomId, Guid messageId)
    {
        var userId = GetUserId();

        if (!await _rooms.IsMemberAsync(roomId, userId))
            throw new HubException("Not a room member.");

        var message = await _db.Messages
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == messageId && m.RoomId == roomId)
            ?? throw new HubException("Message not found in room.");

        var readState = await _db.RoomReadStates
            .FirstOrDefaultAsync(r => r.UserId == userId && r.RoomId == roomId);

        if (readState?.LastReadMessageId == messageId)
            return;

        if (readState is not null)
        {
            var lastSeq = await _db.Messages
                .AsNoTracking()
                .Where(m => m.Id == readState.LastReadMessageId)
                .Select(m => (long?)m.SequenceNumber)
                .FirstOrDefaultAsync();

            if (lastSeq.HasValue && message.SequenceNumber <= lastSeq.Value)
                return;
        }

        var now = DateTime.UtcNow;

        if (readState is null)
        {
            _db.RoomReadStates.Add(new RoomReadState
            {
                UserId = userId,
                RoomId = roomId,
                LastReadMessageId = messageId,
                UpdatedAt = now
            });
        }
        else
        {
            readState.LastReadMessageId = messageId;
            readState.UpdatedAt = now;
        }

        await _db.SaveChangesAsync();

        var payload = new MessageReadPayload(roomId, userId, messageId, now);
        await Clients.Group(roomId.ToString()).SendAsync("MessageRead", payload);
    }

    private Guid GetUserId()
    {
        if (TryGetUserId(out var userId))
            return userId;

        throw new HubException("Unauthorized.");
    }

    private bool TryGetUserId(out Guid userId)
    {
        if (Context.Items.TryGetValue(UserIdItemKey, out var cached) && cached is Guid cachedId)
        {
            userId = cachedId;
            return true;
        }

        var sub = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (sub is not null && Guid.TryParse(sub, out userId))
            return true;

        userId = default;
        return false;
    }
}
