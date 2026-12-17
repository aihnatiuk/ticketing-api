using BuildingBlocks.Application.Abstractions;
using Notification.Module.Domain;

namespace Notification.Module.Persistence.Repositories;

internal interface INotificationRepository : IRepository<OutboundNotification, long>
{
    /// <summary>
    /// Checks whether the notification has already been recorded for the source.
    /// </summary>
    /// <param name="channel">The delivery channel.</param>
    /// <param name="templateKey">The template of the notification.</param>
    /// <param name="sourceId">The id of the entity that caused the notification.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if the notification exists, false otherwise.</returns>
    Task<bool> ExistsAsync(
        NotificationChannel channel,
        string templateKey,
        long sourceId,
        CancellationToken cancellationToken = default
    );
}
