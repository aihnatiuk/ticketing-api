using Notification.Module.Domain;

namespace Notification.Module.Delivery;

/// <summary>
/// Turns the stored payload of one kind of notification into a message. Rendering is independent
/// of the delivery channel.
/// </summary>
internal interface INotificationRenderer
{
    /// <summary>
    /// The template this renderer handles.
    /// </summary>
    string TemplateKey { get; }

    /// <summary>
    /// Renders the notification.
    /// </summary>
    /// <param name="notification">The notification to render.</param>
    /// <returns>The message content.</returns>
    /// <exception cref="System.Text.Json.JsonException">The payload cannot be read.</exception>
    RenderedNotification Render(OutboundNotification notification);
}
