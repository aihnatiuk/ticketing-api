using System.Net.Http.Json;
using BuildingBlocks.Tests;
using BuildingBlocks.Tests.Extensions;
using Catalog.Application.Features.Events.PublishEvent;
using Catalog.Contracts.IntegrationEvents;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;
using Catalog.Infrastructure.Persistence;

namespace Catalog.IntegrationTests.Events;

[Collection(nameof(CatalogIntegrationTestsCollection))]
public class PublishEventIntegrationTests(IntegrationTestWebApplicationFactory factory)
    : CatalogIntegrationTestBase(factory)
{
    [Fact]
    public async Task PublishEvent_AllOk_ShouldPublishEventAndSaveOutbox()
    {
        Event @event = await GivenPublishableEvent();
        PublishEventCommand command = new(@event.Id);

        HttpResponseMessage response = await ApiClient.PostAsJsonAsync(
            TestUrls.GetEventPublishUrl(@event.Id),
            command,
            CancellationToken
        );

        await response.AssertSuccessStatusCodeAsync(CancellationToken);
        Assert.Equal(EventStatus.Published, await GetEventStatusAsync(@event.Id));

        EventPublishedIntegrationEvent integrationEvent = await GetSingleOutboxEventAsync<
            CatalogDbContext,
            EventPublishedIntegrationEvent
        >();
        Assert.Equal(@event.Id, integrationEvent.EventId);

        var expectedSeatIds = @event
            .Venue!.Sections.Where(s => s.Type == SectionType.ReservedSeating)
            .SelectMany(s => s.Rows.SelectMany(r => r.Seats.Select(seat => seat.Id)))
            .ToArray();
        Assert.Equal(expectedSeatIds.OrderBy(x => x), integrationEvent.SeatIds.OrderBy(x => x));

        var expectedGeneralAdmissions = @event
            .Venue.Sections.Where(s => s.Type == SectionType.GeneralAdmission)
            .Select(s => new GeneralAdmissionSectionDto(s.Id, (int)s.Capacity!));
        Assert.Equal(
            expectedGeneralAdmissions.OrderBy(a => a.SectionId),
            integrationEvent.GeneralAdmissionSections.OrderBy(s => s.SectionId)
        );
    }
}
