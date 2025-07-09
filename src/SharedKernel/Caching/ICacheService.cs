namespace ApiGw.SharedKernel.Caching
{
    public interface ICacheService
    {
        Task<T?> GetAsync<T>(string cacheKey, CancellationToken cancellationToken = default) where T : class;
        Task SetAsync<T>(string cacheKey, T value, CancellationToken cancellationToken = default) where T : class;
        Task SetAsync<T>(string cacheKey, T value, int expiryMinutes, CancellationToken cancellationToken = default) where T : class;
    }
}
