using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using backend.DTOs;
using backend.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[Authorize]
[Route("api/[controller]")]
public class RoomsController : ApiControllerBase
{
    private readonly IRoomService _rooms;
    private readonly IMessageService _messages;

    public RoomsController(IRoomService rooms, IMessageService messages)
    {
        _rooms = rooms;
        _messages = messages;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var rooms = await _rooms.GetForUserAsync(CurrentUserId(), ct);
        return Success(rooms);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRoomRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationErrorResponse();

        var room = await _rooms.CreateAsync(CurrentUserId(), request.Name, ct);
        return Success(room, "Room created.", StatusCodes.Status201Created);
    }

    [HttpPost("direct")]
    public async Task<IActionResult> CreateDirect([FromBody] CreateDirectRoomRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationErrorResponse();

        var room = await _rooms.CreateDirectAsync(CurrentUserId(), request.OtherUserId, ct);
        return Success(room, "Direct room ready.");
    }

    [HttpPost("{id:guid}/members")]
    public async Task<IActionResult> AddMember(
        Guid id,
        [FromBody] AddRoomMemberRequest request,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationErrorResponse();

        await _rooms.AddMemberAsync(id, CurrentUserId(), request.UserId, ct);
        return Success<object?>(null, "Member added.");
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(
        Guid id,
        [FromQuery] MessageHistoryQuery query,
        CancellationToken ct)
    {
        var result = await _messages.GetRoomHistoryAsync(
            id, CurrentUserId(), query.Before, query.Limit, ct);
        return CursorSuccess(result.Data, result.HasMore, result.NextCursor);
    }

    [HttpGet("{id:guid}/messages/since")]
    public async Task<IActionResult> GetMessagesSince(
        Guid id,
        [FromQuery] MessagesSinceQuery query,
        CancellationToken ct)
    {
        var messages = await _messages.GetMessagesSinceAsync(
            id, CurrentUserId(), query.AfterSequence, query.After, query.Limit, ct);
        return Success(messages);
    }

    private Guid CurrentUserId()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (sub is null || !Guid.TryParse(sub, out var userId))
            throw new UnauthorizedAccessException("Invalid token.");

        return userId;
    }
}
