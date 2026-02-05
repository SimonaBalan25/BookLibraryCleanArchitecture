using BookLibraryCleanArchitecture.Domain.Contracts.Services;
using Microsoft.Extensions.Caching.Memory;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookLibraryCleanArchitecture.Application.Services
{
    public class CacheService : ICacheService
    {
        private readonly IMemoryCache _cache;
        private readonly HashSet<string> _bookCacheKeys = new();

        public CacheService(IMemoryCache cache)
        {
            _cache = cache;
        }

        public void Set(string key, object value, TimeSpan duration)
        {
            _cache.Set(key, value, duration);
            _bookCacheKeys.Add(key);
        }

        public T? Get<T>(string key)
        {
            return _cache.TryGetValue(key, out var value) ? (T?)value : default;
        }

        public void Remove(string key)
        {
            _cache.Remove(key);
            _bookCacheKeys.Remove(key);
        }

        public void InvalidateAllBookEntries()
        {
            foreach (var key in _bookCacheKeys.ToList())
            {
                _cache.Remove(key);
            }

            _bookCacheKeys.Clear();
        }

        public string GenerateBookCacheKey(int pageIndex, int pageSize, string searchTerm)
        {
            return $"books-page-{pageIndex}-size-{pageSize}-query-{searchTerm?.ToLower()}";
        }
    }

}
