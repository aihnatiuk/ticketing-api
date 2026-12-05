using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Catalog.Application.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Catalog.Application.Features.Events.UpdateEvent;

internal sealed class UpdateEventCommandHandler(
    IEventRepository events,
    IUnitOfWork<CatalogModule> unitOfWork
) : ICommandHandler<UpdateEventCommand>
{
    public async Task<Result> HandleAsync(
        UpdateEventCommand command,
        CancellationToken cancellationToken = default
    )
    {
        Event? @event = await events.GetByIdAsync(command.Id, cancellationToken);
        if (@event is null)
        {
            return EventErrors.NotFound(command.Id);
        }

        if (@event.Status is EventStatus.Completed)
        {
            return EventErrors.CannotModifyCompleted(@event.Id);
        }

        if (@event.Status is not EventStatus.Created && @event.Currency != command.Currency)
        {
            return EventErrors.CannotChangeCurrency(@event.Id, @event.Status);
        }

        @event.Title = command.Title;
        @event.Description = command.Description;
        @event.StartsAt = command.StartsAt;
        @event.EndsAt = command.EndsAt;
        @event.Currency = command.Currency;

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return EventErrors.ConcurrentModification(@event.Id);
        }

        return Result.Success();
    }
}
