namespace backend.Models;

public class RoomReadState
{
    public Guid UserId { get; set; }
    public Guid RoomId { get; set; }
    public Guid LastReadMessageId { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User User { get; set; } = null!;
    public Room Room { get; set; } = null!;
    public Message LastReadMessage { get; set; } = null!;
}
