using BuildingBlocks.Tests;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;
using Catalog.Domain.ValueObjects;
using Catalog.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.IntegrationTests;

public class CatalogIntegrationTestBase : IntegrationTestBase
{
    public CatalogIntegrationTestBase(IntegrationTestWebApplicationFactory factory)
        : base(factory)
    {
        DbContext = Services.GetRequiredService<CatalogDbContext>();
        DbContext.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    internal CatalogDbContext DbContext { get; }

    protected async Task<Venue> GivenVenueWithCompleteLayout()
    {
        var venue = new Venue
        {
            Name = "Test Venue",
            Address = new Address(Street: "123 Main St", City: "Test City", CountryCode: "US"),
        };

        var pricingZone1 = new PricingZone { Label = "Pricing Zone 1", VenueId = venue.Id };
        var pricingZone2 = new PricingZone { Label = "Pricing Zone 2", VenueId = venue.Id };

        var generalAdmissionSection = Section.Create(
            label: "Section 1",
            type: SectionType.GeneralAdmission,
            capacity: 100,
            venueId: venue.Id,
            pricingZoneId: pricingZone1.Id
        );
        var reservedSeatingSection = Section.Create(
            label: "Section 2",
            type: SectionType.ReservedSeating,
            capacity: null,
            venueId: venue.Id,
            pricingZoneId: pricingZone2.Id
        );
        reservedSeatingSection.Rows.Add(
            new Row
            {
                Label = "Row A",
                SectionId = default,
                Seats =
                [
                    new Seat { Label = "Seat 1", RowId = default },
                    new Seat { Label = "Seat 2", RowId = default },
                ],
            }
        );

        pricingZone1.Sections.Add(generalAdmissionSection);
        pricingZone2.Sections.Add(reservedSeatingSection);

        venue.PricingZones.Add(pricingZone1);
        venue.PricingZones.Add(pricingZone2);
        venue.Sections.Add(generalAdmissionSection);
        venue.Sections.Add(reservedSeatingSection);

        DbContext.Venues.Add(venue);
        await DbContext.SaveChangesAsync();

        return venue;
    }

    protected async Task<TicketType[]> GivenDefaultTicketTypes()
    {
        var ticketType1 = new TicketType { Label = "Adult" };
        var ticketType2 = new TicketType { Label = "Child" };

        DbContext.TicketTypes.Add(ticketType1);
        DbContext.TicketTypes.Add(ticketType2);
        await DbContext.SaveChangesAsync();

        return [ticketType1, ticketType2];
    }

    protected async Task<Event> GivenPublishableEvent()
    {
        Venue venue = await GivenVenueWithCompleteLayout();
        TicketType[] ticketTypes = await GivenDefaultTicketTypes();

        var @event = new Event
        {
            Title = "Test Event",
            Description = "This is a test event.",
            StartsAt = DateTimeOffset.UtcNow.AddDays(1),
            EndsAt = DateTimeOffset.UtcNow.AddDays(2),
            VenueId = venue.Id,
            Currency = "USD",
            Prices = ticketTypes
                .Select(tt =>
                    venue.PricingZones.Select(pz => new EventPrice
                    {
                        EventId = default,
                        PricingZoneId = pz.Id,
                        TicketTypeId = tt.Id,
                        Amount = 50.00m,
                    })
                )
                .SelectMany(x => x)
                .ToList(),
        };

        DbContext.Events.Add(@event);
        await DbContext.SaveChangesAsync();

        return @event;
    }

    protected Task<EventStatus> GetEventStatusAsync(long eventId)
    {
        return DbContext
            .Events.Where(e => e.Id == eventId)
            .Select(e => e.Status)
            .FirstOrDefaultAsync(CancellationToken);
    }
}
