using System.Net.Http.Json;
using Catalog.Application.Features.EventPrices.CreateEventPrice;
using Catalog.Application.Features.Events.CreateEvent;
using Catalog.Application.Features.PricingZones.CreatePricingZone;
using Catalog.Application.Features.Rows.CreateRows;
using Catalog.Application.Features.Seats.CreateSeats;
using Catalog.Application.Features.Sections.CreateSections;
using Catalog.Application.Features.TicketTypes.CreateTicketType;
using Catalog.Application.Features.Venues.CreateVenue;

namespace E2ETests.ApiClients;

public sealed class CatalogApi(HttpClient httpClient)
{
    public async Task<long> CreateTicketTypeAsync(string label, CancellationToken cancellationToken)
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            "ticketTypes",
            new CreateTicketTypeCommand(label),
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<long>(cancellationToken);
    }

    public async Task<long> CreateVenueAsync(
        CreateVenueCommand command,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            "venues",
            command,
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<long>(cancellationToken);
    }

    public async Task<long> CreatePricingZoneAsync(
        long venueId,
        string label,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            $"venues/{venueId}/pricing-zones",
            new CreatePricingZoneCommand(venueId, label),
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<long>(cancellationToken);
    }

    public async Task<long> CreateSectionAsync(
        long venueId,
        CreateSectionInput section,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            $"venues/{venueId}/sections",
            new CreateSectionsCommand(venueId, [section]),
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        IReadOnlyList<long> sectionIds = await responseMessage.ReadApiResponseAsync<
            IReadOnlyList<long>
        >(cancellationToken);
        if (sectionIds.Count != 1)
        {
            throw new ApiClientException($"Expected one section id, got {sectionIds.Count}.");
        }

        return sectionIds[0];
    }

    public async Task<long> CreateRowAsync(
        long sectionId,
        string label,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            $"sections/{sectionId}/rows",
            new CreateRowsCommand(sectionId, [new CreateRowInput(label)]),
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        IReadOnlyList<long> rowIds = await responseMessage.ReadApiResponseAsync<
            IReadOnlyList<long>
        >(cancellationToken);
        if (rowIds.Count != 1)
        {
            throw new ApiClientException($"Expected one row id, got {rowIds.Count}.");
        }

        return rowIds[0];
    }

    public async Task<IReadOnlyList<long>> CreateSeatsAsync(
        long rowId,
        IReadOnlyList<string> seatLabels,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            $"rows/{rowId}/seats",
            new CreateSeatsCommand(
                rowId,
                seatLabels.Select(label => new CreateSeatInput(label)).ToList()
            ),
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<IReadOnlyList<long>>(cancellationToken);
    }

    public async Task<long> CreateEventAsync(
        CreateEventCommand command,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            "events",
            command,
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<long>(cancellationToken);
    }

    public async Task<long> CreateEventPriceAsync(
        long eventId,
        long pricingZoneId,
        long ticketTypeId,
        decimal amount,
        CancellationToken cancellationToken
    )
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsJsonAsync(
            $"events/{eventId}/prices",
            new CreateEventPriceCommand(eventId, pricingZoneId, ticketTypeId, amount),
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);

        return await responseMessage.ReadApiResponseAsync<long>(cancellationToken);
    }

    public async Task PublishEventAsync(long eventId, CancellationToken cancellationToken)
    {
        HttpResponseMessage responseMessage = await httpClient.PostAsync(
            $"events/{eventId}/publish",
            null,
            cancellationToken
        );
        await responseMessage.EnsureApiSuccessAsync(cancellationToken);
    }
}
