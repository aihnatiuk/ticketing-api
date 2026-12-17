using BuildingBlocks.Domain.Results;
using Notification.Module.Domain;

namespace Notification.Module.Delivery;

/// <summary>
/// Errors raised while delivering a notification.
/// </summary>
internal static class DeliveryErrors
{
    public static Error ChannelNotRegistered(NotificationChannel channel) =>
        new("Delivery.ChannelNotRegistered", $"No channel is registered for {channel}.", ErrorType.Permanent);

    public static Error RendererNotRegistered(string templateKey) =>
        new(
            "Delivery.RendererNotRegistered",
            $"No renderer is registered for template '{templateKey}'.",
            ErrorType.Permanent
        );

    public static Error RenderingFailed(string reason) =>
        new("Delivery.RenderingFailed", $"Rendering failed: {reason}", ErrorType.Permanent);

    public static Error ProviderUnavailable(string reason) =>
        new("Delivery.ProviderUnavailable", reason, ErrorType.Transient);

    public static Error ProviderRejected(string reason) =>
        new("Delivery.ProviderRejected", reason, ErrorType.Permanent);
}
