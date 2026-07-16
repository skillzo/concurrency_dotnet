namespace backend.DTOs;

public class MessageHistoryQuery
{
    public DateTime? Before { get; set; }
    public int Limit { get; set; } = 50;
}

public class MessagesSinceQuery
{
    public long? AfterSequence { get; set; }
    public DateTime? After { get; set; }
    public int Limit { get; set; } = 100;
}
