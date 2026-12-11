using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using BuildingBlocks.Presentation.Extensions;
using Catalog.Application.Features.EventPrices.Common;
using Catalog.Application.Features.EventPrices.CreateEventPrice;
using Catalog.Application.Features.EventPrices.GetEventPriceById;
using Catalog.Presentation.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Presentation.API.EventPrices;

[Route("[controller]")]
[ApiController]
public class EventPricesController : ControllerBase
{
    [HttpGet("{eventPriceId:long}")]
    [ResponseCache(CacheProfileName = CacheProfiles.Never)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventPriceDto>> GetById(
        [FromRoute] long eventPriceId,
        [FromServices] IQueryHandler<GetEventPriceByIdQuery, EventPriceDto> handler,
        CancellationToken cancellationToken
    )
    {
        Result<EventPriceDto> result = await handler.HandleAsync(
            new GetEventPriceByIdQuery(eventPriceId),
            cancellationToken
        );

        return result.IsSuccess ? result.Value : this.ToProblem(result.Error);
    }

    [HttpPost("/events/{eventId:long}/prices")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<long>> Create(
        [FromRoute] long eventId,
        [FromBody] CreateEventPriceCommand command,
        [FromServices] ICommandHandler<CreateEventPriceCommand, long> handler,
        CancellationToken cancellationToken
    )
    {
        command = command with { EventId = eventId };
        Result<long> result = await handler.HandleAsync(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { eventPriceId = result.Value }, result.Value)
            : this.ToProblem(result.Error);
    }
}
