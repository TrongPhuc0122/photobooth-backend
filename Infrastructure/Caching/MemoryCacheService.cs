using Application.Interfaces.Services.Caching;
using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace Infrastructure.Caching
{
    public class MemoryCacheService : ICacheService
    {
        private readonly IMemoryCache _cache;
        private readonly ConcurrentDictionary<string, byte> _keys = new();

        public MemoryCacheService(IMemoryCache cache) => _cache = cache;

        public Task<T?> GetAsync<T>(string key)
            => Task.FromResult(_cache.TryGetValue(key, out T? value) ? value : default);

        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
        {
            var options = new MemoryCacheEntryOptions();
            if (expiration.HasValue)
                options.SetAbsoluteExpiration(expiration.Value);
            options.RegisterPostEvictionCallback((k, _, reason, _) =>
            {
                if (reason != EvictionReason.Replaced)
                    _keys.TryRemove((string)k, out _);
            });

            _cache.Set(key, value, options);
            _keys[key] = 0;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key)
        {
            _cache.Remove(key);
            _keys.TryRemove(key, out _);
            return Task.CompletedTask;
        }

        public Task RemoveByPrefixAsync(string prefix)
        {
            foreach (var key in _keys.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList())
            {
                _cache.Remove(key);
                _keys.TryRemove(key, out _);
            }
            return Task.CompletedTask;
        }
    }
}