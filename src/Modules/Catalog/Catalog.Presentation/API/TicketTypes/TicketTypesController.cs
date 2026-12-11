using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using BuildingBlocks.Presentation.Extensions;
using Catalog.Application.Features.TicketTypes.Common;
using Catalog.Application.Features.TicketTypes.CreateTicketType;
using Catalog.Application.Features.TicketTypes.GetTicketTypeById;
using Catalog.Presentation.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Catalog.Presentation.API.TicketTypes;

[Route("[controller]")]
[ApiController]
public class TicketTypesController : ControllerBase
{
    [HttpGet("{ticketTypeId:long}")]
    [ResponseCache(CacheProfileName = CacheProfiles.DefaultPublic)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketTypeDto>> GetById(
        [FromRoute] long ticketTypeId,
        [FromServices] IQueryHandler<GetTicketTypeByIdQuery, TicketTypeDto> handler,
        CancellationToken cancellationToken
    )
    {
        Result<TicketTypeDto> result = await handler.HandleAsync(
            new GetTicketTypeByIdQuery(ticketTypeId),
            cancellationToken
        );

        return result.IsSuccess ? result.Value : this.ToProblem(result.Error);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<long>> Create(
        [FromBody] CreateTicketTypeCommand command,
        [FromServices] ICommandHandler<CreateTicketTypeCommand, long> handler,
        CancellationToken cancellationToken
    )
    {
        Result<long> result = await handler.HandleAsync(command, cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(GetById), new { ticketTypeId = result.Value }, result.Value)
            : this.ToProblem(result.Error);
    }
}
