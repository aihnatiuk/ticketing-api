namespace Booking.Application.Caching;

public interface IBookingCache
{
    Task InvalidateAvailabilityCacheAsync(long eventId, CancellationToken cancellationToken = default);
}
