using BuildingBlocks.Application.Abstractions;

namespace BuildingBlocks.Application.Caching;

public interface ICachedQuery<out TResponse> : IQuery<TResponse>
{
    string CacheKey { get; }

    TimeSpan? ExpiresIn { get; }
}
