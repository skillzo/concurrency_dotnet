namespace backend.Common;

public record CursorPagedResult<T>(
    IReadOnlyList<T> Data,
    bool HasMore,
    DateTime? NextCursor)
{
    public static CursorPagedResult<T> Create(
        IReadOnlyList<T> data,
        bool hasMore,
        DateTime? nextCursor) =>
        new(data, hasMore, nextCursor);
}
