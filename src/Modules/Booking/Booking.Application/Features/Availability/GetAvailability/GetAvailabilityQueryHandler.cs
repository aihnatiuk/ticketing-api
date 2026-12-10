using Booking.Application.Abstractions;
using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Microsoft.EntityFrameworkCore;

namespace Booking.Application.Features.Availability.GetAvailability;

internal sealed class GetAvailabilityQueryHandler(IBookingDbContext db)
    : IQueryHandler<GetAvailabilityQuery, AvailabilityDto>
{
    public async Task<Result<AvailabilityDto>> HandleAsync(
        GetAvailabilityQuery query,
        CancellationToken cancellationToken = default
    )
    {
        List<DedicatedSeatAvailabilityDto> dedicatedSeats = await db
            .DedicatedSeats.AsNoTracking()
            .Where(s => s.EventId == query.EventId)
            .OrderBy(s => s.CatalogSeatId)
            .Select(s => new DedicatedSeatAvailabilityDto(s.CatalogSeatId, s.Status))
            .ToListAsync(cancellationToken);

        List<GeneralSeatAvailabilityDto> generalSeats = await db
            .GeneralAdmissions.AsNoTracking()
            .Where(s => s.EventId == query.EventId)
            .OrderBy(s => s.CatalogSectionId)
            .Select(s => new GeneralSeatAvailabilityDto(
                s.CatalogSectionId,
                s.TotalSeats,
                s.AvailableSeats
            ))
            .ToListAsync(cancellationToken);

        if (dedicatedSeats.Count == 0 && generalSeats.Count == 0)
        {
            return AvailabilityErrors.EventNotFound(query.EventId);
        }

        return new AvailabilityDto(query.EventId, dedicatedSeats, generalSeats);
    }
}
