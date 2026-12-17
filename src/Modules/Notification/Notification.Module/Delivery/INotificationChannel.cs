using BuildingBlocks.Domain.Results;
using Notification.Module.Domain;

namespace Notification.Module.Delivery;

/// <summary>
/// Delivers rendered notifications through one delivery method.
/// </summary>
internal interface INotificationChannel
{
    /// <summary>
    /// Sends the message.
    /// </summary>
    /// <param name="recipient">The channel-specific address of the recipient.</param>
    /// <param name="message">The rendered message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A result indicating whether the notification was sent.
    /// <see cref="ErrorType.Transient"/> when a retry may succeed.
    /// <see cref="ErrorType.Permanent"/> when a retry won't succeed.
    /// </returns>
    Task<Result> SendAsync(
        string recipient,
        RenderedNotification message,
        CancellationToken cancellationToken = default
    );
}
