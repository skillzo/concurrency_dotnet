namespace backend.DTOs;

public record MessageResponse(
    Guid Id,
    string Content,
    DateTime SentAt,
    Guid SenderId,
    string SenderUsername);

public class MessageHistoryQuery
{
    public DateTime? Before { get; set; }
    public int Limit { get; set; } = 50;
}
