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
        var rooms = await _rooms.GetAllAsync(ct);
        return Success(rooms);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRoomRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
            return ValidationErrorResponse();

        var room = await _rooms.CreateAsync(request.Name, ct);
        return Success(room, "Room created.", StatusCodes.Status201Created);
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<IActionResult> GetMessages(
        Guid id,
        [FromQuery] MessageHistoryQuery query,
        CancellationToken ct)
    {
        var result = await _messages.GetRoomHistoryAsync(id, query.Before, query.Limit, ct);
        return CursorSuccess(result.Data, result.HasMore, result.NextCursor);
    }
}
