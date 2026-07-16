using backend.Interface;
using StackExchange.Redis;

namespace backend.Infrastructure;

public class PresenceService : IPresenceService
{
    private readonly IConnectionMultiplexer _redis;
    private static readonly TimeSpan ConnectionTtl = TimeSpan.FromMinutes(30);

    public PresenceService(IConnectionMultiplexer redis) => _redis = redis;

    private static string UserKey(Guid userId) => $"presence:user:{userId}";

    public async Task AddConnectionAsync(Guid userId, string connectionId, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var key = UserKey(userId);
        await db.SetAddAsync(key, connectionId);
        await db.KeyExpireAsync(key, ConnectionTtl);
    }

    public async Task RemoveConnectionAsync(Guid userId, string connectionId, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var key = UserKey(userId);
        await db.SetRemoveAsync(key, connectionId);

        if (await db.SetLengthAsync(key) == 0)
            await db.KeyDeleteAsync(key);
    }

    public async Task<IReadOnlyList<string>> GetConnectionsAsync(Guid userId, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var values = await db.SetMembersAsync(UserKey(userId));
        return values.Select(v => v.ToString()).ToList();
    }

    public async Task<bool> IsOnlineAsync(Guid userId, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        return await db.SetLengthAsync(UserKey(userId)) > 0;
    }

    public async Task RefreshTtlAsync(CancellationToken ct = default)
    {
        var endpoints = _redis.GetEndPoints();
        if (endpoints.Length == 0) return;

        var server = _redis.GetServer(endpoints[0]);
        var db = _redis.GetDatabase();

        await foreach (var key in server.KeysAsync(pattern: "presence:user:*"))
        {
            if (ct.IsCancellationRequested) break;
            if (await db.SetLengthAsync(key) == 0)
                await db.KeyDeleteAsync(key);
            else
                await db.KeyExpireAsync(key, ConnectionTtl);
        }
    }
}
