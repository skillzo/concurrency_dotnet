namespace backend.Interface;

public interface IPresenceService
{
    Task AddConnectionAsync(Guid userId, string connectionId, CancellationToken ct = default);
    Task RemoveConnectionAsync(Guid userId, string connectionId, CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetConnectionsAsync(Guid userId, CancellationToken ct = default);
    Task<bool> IsOnlineAsync(Guid userId, CancellationToken ct = default);
    Task RefreshTtlAsync(CancellationToken ct = default);
}
