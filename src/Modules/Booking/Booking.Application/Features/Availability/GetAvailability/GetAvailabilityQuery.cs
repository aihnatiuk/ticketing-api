using Booking.Application.Caching;
using BuildingBlocks.Application.Caching;

namespace Booking.Application.Features.Availability.GetAvailability;

public sealed record GetAvailabilityQuery(long EventId) : ICachedQuery<AvailabilityDto>
{
    public string CacheKey => CacheKeys.Availability(EventId);

    public TimeSpan? ExpiresIn => TimeSpan.FromSeconds(30);
}
