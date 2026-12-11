using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Microsoft.Extensions.Caching.Hybrid;

namespace BuildingBlocks.Application.Caching;

/// <summary>
/// A decorator that enables caching for query handlers without writing boilerplate code.
/// It doesn't cache the handler's response if it is unsuccessful.
/// </summary>
/// <typeparam name="TQuery">The type of the query being handled.</typeparam>
/// <typeparam name="TResponse">The type of the response returned by the query handler.
/// Only immutable types are currently supported.</typeparam>
/// <param name="decorated">The query handler that must be decorated.</param>
/// <param name="cache">The cache service.</param>
internal class CachedQueryHandlerDecorator<TQuery, TResponse>(
    IQueryHandler<TQuery, TResponse> decorated,
    HybridCache cache
) : IQueryHandler<TQuery, TResponse>
    where TQuery : ICachedQuery<TResponse>
{
    public Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
    {
        return cache
            .GetOrCreateAsync(
                query.CacheKey,
                factory: async (context, token) =>
                {
                    Result<TResponse> result = await decorated.HandleAsync(query, token);
                    if (result.IsFailure)
                    {
                        context.Flags =
                            HybridCacheEntryFlags.DisableLocalCacheWrite
                            | HybridCacheEntryFlags.DisableDistributedCacheWrite;
                    }

                    return result;
                },
                options: new HybridCacheEntryOptions
                {
                    Expiration = query.ExpiresIn,
                    LocalCacheExpiration = query.ExpiresIn,
                },
                cancellationToken: cancellationToken
            )
            .AsTask();
    }
}
