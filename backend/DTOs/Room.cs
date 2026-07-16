using System.ComponentModel.DataAnnotations;
using backend.Models;

namespace backend.DTOs;

public class CreateRoomRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;
}

public class AddRoomMemberRequest
{
    [Required]
    public Guid UserId { get; set; }
}

public class CreateDirectRoomRequest
{
    [Required]
    public Guid OtherUserId { get; set; }
}

public record MessagePreview(Guid Id, string Content, DateTime SentAt, Guid SenderId, string SenderUsername);

public record RoomResponse(
    Guid Id,
    string Name,
    RoomType Type,
    MessagePreview? LastMessage);
