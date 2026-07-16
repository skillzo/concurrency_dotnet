namespace backend.Interface;

public interface IRateLimiter
{
    Task<bool> IsAllowedAsync(Guid userId, CancellationToken ct = default);
}
