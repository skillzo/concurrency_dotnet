using System.ComponentModel.DataAnnotations;

namespace backend.DTOs;

public class CreateRoomRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = null!;
}

public record RoomResponse(Guid Id, string Name);
