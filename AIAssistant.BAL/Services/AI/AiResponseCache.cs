using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace AIAssistant.BAL.Services.AI
{
    public interface IAiResponseCache
    {
        bool TryGet(int userId, string userMessage, out AiResult result);
        void Set(int userId, string userMessage, AiResult result, TimeSpan? ttl = null);
        int HitCount { get; }
        int MissCount { get; }
    }

    /// <summary>
    /// Process-wide LRU cache for LLM parse results. Keys by (userId, normalised message)
    /// so two users sending the same phrase don't pollute each other's context.
    /// Only callers should put entries that are SAFE TO REPLAY (no DB side-effects),
    /// because the cached AiResult is returned verbatim on a hit.
    /// </summary>
    public class AiResponseCache : IAiResponseCache
    {
        private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(10);
        private readonly IMemoryCache _cache;
        private int _hits;
        private int _misses;

        public AiResponseCache(IMemoryCache cache) { _cache = cache; }

        public int HitCount => _hits;
        public int MissCount => _misses;

        public bool TryGet(int userId, string userMessage, out AiResult result)
        {
            var key = BuildKey(userId, userMessage);
            if (_cache.TryGetValue<AiResult>(key, out var cached) && cached != null)
            {
                Interlocked.Increment(ref _hits);
                result = cached;
                return true;
            }
            Interlocked.Increment(ref _misses);
            result = null!;
            return false;
        }

        public void Set(int userId, string userMessage, AiResult result, TimeSpan? ttl = null)
        {
            var key = BuildKey(userId, userMessage);
            _cache.Set(key, result, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl ?? DefaultTtl,
                Size = 1,
            });
        }

        private static string BuildKey(int userId, string userMessage)
        {
            var normalized = (userMessage ?? string.Empty).Trim().ToLowerInvariant();
            using var sha = SHA256.Create();
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(normalized));
            return $"ai:{userId}:{Convert.ToHexString(hash, 0, 12)}";
        }
    }
}
