using Microsoft.Extensions.Caching.Memory;

namespace EventMngt.Infrastructure.Identity;

/// <summary>
/// The API caches each user's security stamp for a few seconds so it doesn't hit the database on every request.
/// Whenever the stamp, status or active flag changes, the entry is removed so old tokens stop working at once.
/// </summary>
public static class UserSessionCache
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(30);
    public static string Key(Guid userId) => $"user-stamp:{userId}";
    public static void Evict(IMemoryCache cache, Guid userId) => cache.Remove(Key(userId));
}
