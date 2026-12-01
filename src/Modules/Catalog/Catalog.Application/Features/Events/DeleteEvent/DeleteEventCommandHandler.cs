using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Domain.Results;
using Catalog.Application.Abstractions;
using Catalog.Domain.Entities;
using Catalog.Domain.Enums;

namespace Catalog.Application.Features.Events.DeleteEvent;

internal sealed class DeleteEventCommandHandler(
    IEventRepository events,
    IUnitOfWork<CatalogModule> unitOfWork
) : ICommandHandler<DeleteEventCommand>
{
    public async Task<Result> HandleAsync(
        DeleteEventCommand command,
        CancellationToken cancellationToken = default
    )
    {
        Event? @event = await events.GetByIdAsync(command.EventId, cancellationToken);
        if (@event is null)
        {
            return EventErrors.NotFound(command.EventId);
        }

        if (@event.Status != EventStatus.Created && @event.Status != EventStatus.Completed)
        {
            return EventErrors.CannotDelete(@event.Id, @event.Status);
        }

        events.Remove(@event);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
