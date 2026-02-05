

namespace BookLibraryCleanArchitecture.Domain.Contracts.Services
{
    public interface ICacheService
    {
        void Set(string key, object value, TimeSpan duration);
        T? Get<T>(string key);
        void Remove(string key);
        void InvalidateAllBookEntries();
        string GenerateBookCacheKey(int pageIndex, int pageSize, string searchTerm);
    }
}
