using Booking.Application.Features.Availability.GetAvailability;
using BuildingBlocks.Tests.Utils;
using Catalog.Application.Features.Events.CreateEvent;
using Catalog.Application.Features.Sections.CreateSections;
using Catalog.Application.Features.Venues.Common;
using Catalog.Application.Features.Venues.CreateVenue;
using Catalog.Domain.Enums;
using E2ETests.ApiClients;

namespace E2ETests.Utils;

/// <summary>
/// Class with reusable helper methods that execute complex seeding operations
/// and put the system into the state required for the test.
/// </summary>
public sealed class TestScenario(
    CatalogApi catalogApi,
    BookingApi bookingApi,
    CancellationToken cancellationToken
)
{
    /// <summary>
    /// Creates a venue with a fixed layout and a published event on it.
    /// </summary>
    public async Task<PublishedEvent> GivenEventReadyForOrderingAsync()
    {
        VenueLayout venue = await GivenVenueWithLayoutAsync();

        return await GivenPublishedEventAsync(venue);
    }

    public async Task<VenueLayout> GivenVenueWithLayoutAsync()
    {
        long venueId = await catalogApi.CreateVenueAsync(
            new CreateVenueCommand("Test venue", new AddressDto("Test Street", "Test City", "US")),
            cancellationToken
        );

        long pricingZoneId = await catalogApi.CreatePricingZoneAsync(
            venueId,
            "Zone 1",
            cancellationToken
        );

        long sectionId = await catalogApi.CreateSectionAsync(
            venueId,
            new CreateSectionInput("Section A", SectionType.ReservedSeating, null, pricingZoneId),
            cancellationToken
        );

        long rowId = await catalogApi.CreateRowAsync(sectionId, "A", cancellationToken);

        IReadOnlyList<long> seatIds = await catalogApi.CreateSeatsAsync(
            rowId,
            Enumerable.Range(1, 10).Select(seatLabel => seatLabel.ToString()).ToList(),
            cancellationToken
        );

        long generalAdmissionZoneId = await catalogApi.CreatePricingZoneAsync(
            venueId,
            "Zone 2",
            cancellationToken
        );

        const int generalAdmissionCapacity = 20;
        long generalAdmissionSectionId = await catalogApi.CreateSectionAsync(
            venueId,
            new CreateSectionInput(
                "Section B",
                SectionType.GeneralAdmission,
                generalAdmissionCapacity,
                generalAdmissionZoneId
            ),
            cancellationToken
        );

        return new VenueLayout(
            venueId,
            [pricingZoneId, generalAdmissionZoneId],
            [sectionId, generalAdmissionSectionId],
            seatIds,
            generalAdmissionSectionId,
            generalAdmissionCapacity
        );
    }

    public async Task<PublishedEvent> GivenPublishedEventAsync(VenueLayout venue)
    {
        long ticketTypeId = await catalogApi.CreateTicketTypeAsync(
            label: Guid.NewGuid().ToString(),
            cancellationToken
        );
        IReadOnlyList<long> ticketTypeIds = [ticketTypeId];

        DateTimeOffset startsAt = DateTimeOffset.UtcNow.AddDays(30);
        long eventId = await catalogApi.CreateEventAsync(
            new CreateEventCommand(
                "Test event",
                "Test description",
                startsAt,
                startsAt.AddHours(3),
                venue.VenueId,
                "USD"
            ),
            cancellationToken
        );

        foreach (long pricingZoneId in venue.PricingZoneIds)
        {
            foreach (long priceTicketTypeId in ticketTypeIds)
            {
                await catalogApi.CreateEventPriceAsync(
                    eventId,
                    pricingZoneId,
                    priceTicketTypeId,
                    25.00m,
                    cancellationToken
                );
            }
        }

        await catalogApi.PublishEventAsync(eventId, cancellationToken);

        PublishedEvent publishedEvent = new(eventId, venue, ticketTypeIds);
        await WaitUntilBookingPopulatesAvailabilityAsync(publishedEvent);

        return publishedEvent;
    }

    private async Task WaitUntilBookingPopulatesAvailabilityAsync(PublishedEvent publishedEvent)
    {
        try
        {
            await Eventually.AssertAsync(
                async timeoutToken =>
                {
                    AvailabilityDto? availability = await bookingApi.GetAvailabilityAsync(
                        publishedEvent.EventId,
                        timeoutToken
                    );
                    if (availability is null)
                    {
                        throw new InvalidOperationException(
                            $"Booking does not know event {publishedEvent.EventId} yet."
                        );
                    }

                    HashSet<long> availableSeatIds = availability
                        .DedicatedSeats.Select(seat => seat.SeatId)
                        .ToHashSet();
                    if (!availableSeatIds.SetEquals(publishedEvent.Venue.SeatIds))
                    {
                        throw new InvalidOperationException(
                            $"Booking has {availableSeatIds.Count} seats registered for event {publishedEvent.EventId}, expected {publishedEvent.Venue.SeatIds.Count}."
                        );
                    }

                    GeneralSeatAvailabilityDto? generalAdmission =
                        availability.GeneralAdmission.SingleOrDefault(section =>
                            section.SectionId == publishedEvent.Venue.GeneralAdmissionSectionId
                        );
                    if (generalAdmission is null)
                    {
                        throw new InvalidOperationException(
                            $"Booking has no general admission section registered for event {publishedEvent.EventId}."
                        );
                    }
                },
                cancellationToken
            );
        }
        catch (TimeoutException exception)
        {
            throw new Exception(
                $"Booking did not expose availability for event {publishedEvent.EventId} within the timeout.",
                exception
            );
        }
    }

    public sealed record VenueLayout(
        long VenueId,
        IReadOnlyList<long> PricingZoneIds,
        IReadOnlyList<long> SectionIds,
        IReadOnlyList<long> SeatIds,
        long GeneralAdmissionSectionId,
        int GeneralAdmissionCapacity
    );

    public sealed record PublishedEvent(
        long EventId,
        VenueLayout Venue,
        IReadOnlyList<long> TicketTypeIds
    );
}
