using Booking.Application.Caching;
using Microsoft.Extensions.Caching.Hybrid;

namespace Booking.Infrastructure.Caching;

internal sealed class BookingCache(HybridCache cache) : IBookingCache
{
    public Task InvalidateAvailabilityCacheAsync(long eventId, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(CacheKeys.Availability(eventId), cancellationToken).AsTask();
}
