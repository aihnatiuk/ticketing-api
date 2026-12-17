namespace Notification.Module.Domain;

public enum NotificationStatus
{
    /// <summary>
    /// Waiting to be delivered, either for the first time or for a retry.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Accepted by the delivery provider.
    /// </summary>
    Sent = 1,

    /// <summary>
    /// Delivery was given up: the failure is permanent or the attempts are exhausted.
    /// </summary>
    Failed = 2,
}
