using System.Text.Json;
using Booking.Contracts.IntegrationEvents;
using BuildingBlocks.Application.Abstractions;
using BuildingBlocks.Application.Messaging;
using Notification.Module.Domain;
using Notification.Module.Persistence.Repositories;
using Notification.Module.Templates;
using Notification.Module.Templates.OrderConfirmation;

namespace Notification.Module.EventHandlers;

/// <summary>
/// Queues an order confirmation for delivery once the order has succeeded.
/// </summary>
internal sealed class OrderSucceededIntegrationEventHandler(
    INotificationRepository notifications,
    IUnitOfWork<NotificationModule> unitOfWork,
    TimeProvider timeProvider
) : IIntegrationEventHandler<OrderSucceededIntegrationEvent>
{
    public async Task HandleAsync(
        OrderSucceededIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default
    )
    {
        const NotificationChannel channel = NotificationChannel.Email;

        bool alreadyQueued = await notifications.ExistsAsync(
            channel,
            NotificationTemplates.OrderConfirmation,
            integrationEvent.OrderId,
            cancellationToken
        );
        if (alreadyQueued)
        {
            return;
        }

        var payload = new OrderConfirmationPayload(
            integrationEvent.OrderId,
            integrationEvent.Currency,
            integrationEvent.TotalPrice,
            [.. integrationEvent.Lines.Select(l => new OrderConfirmationLine(l.Type, l.Quantity, l.UnitPrice))]
        );

        notifications.Add(
            OutboundNotification.Create(
                channel,
                integrationEvent.CustomerEmail,
                NotificationTemplates.OrderConfirmation,
                integrationEvent.OrderId,
                JsonSerializer.Serialize(payload),
                timeProvider.GetUtcNow()
            )
        );

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
