namespace backend.Models;

public class Room
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public RoomType Type { get; set; } = RoomType.Group;
    public Guid CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public long LastSequenceNumber { get; set; }

    public User CreatedBy { get; set; } = null!;
    public ICollection<Message> Messages { get; set; } = new List<Message>();
    public ICollection<RoomMember> Members { get; set; } = new List<RoomMember>();
}
