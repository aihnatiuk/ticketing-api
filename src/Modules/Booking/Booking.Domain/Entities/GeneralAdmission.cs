using BuildingBlocks.Domain;

namespace Booking.Domain.Entities;

public sealed class GeneralAdmission : Entity<long>
{
    public long EventId { get; init; }

    /// <summary>
    /// Points to the Catalog section that allows general admission tickets.
    /// </summary>
    public long CatalogSectionId { get; init; }

    public int TotalSeats { get; init; }

    public int AvailableSeats { get; init; }
}
