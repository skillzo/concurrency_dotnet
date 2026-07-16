using backend.Interface;
using StackExchange.Redis;

namespace backend.Infrastructure;

/// <summary>Redis sliding-window rate limiter (per user).</summary>
public class RedisRateLimiter : IRateLimiter
{
    private readonly IConnectionMultiplexer _redis;
    private readonly int _limit;
    private readonly TimeSpan _window;

    public RedisRateLimiter(IConnectionMultiplexer redis, IConfiguration config)
    {
        _redis = redis;
        _limit = config.GetValue("RateLimit:MessagesPerWindow", 30);
        _window = TimeSpan.FromSeconds(config.GetValue("RateLimit:WindowSeconds", 10));
    }

    public async Task<bool> IsAllowedAsync(Guid userId, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var key = $"ratelimit:msg:{userId}";
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var windowStart = now - (long)_window.TotalMilliseconds;

        var tran = db.CreateTransaction();
        _ = tran.SortedSetRemoveRangeByScoreAsync(key, double.NegativeInfinity, windowStart);
        var countTask = tran.SortedSetLengthAsync(key);
        _ = tran.SortedSetAddAsync(key, $"{now}:{Guid.NewGuid():N}", now);
        _ = tran.KeyExpireAsync(key, _window);

        if (!await tran.ExecuteAsync())
            return true;

        return await countTask < _limit;
    }
}
