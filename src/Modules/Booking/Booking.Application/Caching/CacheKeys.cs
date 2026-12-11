namespace Booking.Application.Caching;

public static class CacheKeys
{
    public static string Availability(long eventId) => $"availability:{eventId}";
}
