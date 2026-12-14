using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Exceptions;

namespace Notification.Module.Domain;

/// <summary>
/// A notification waiting to be delivered through one channel.
/// </summary>
public sealed class OutboundNotification : Entity<long>
{
    /// <summary>
    /// The number of delivery attempts after which a failing notification is given up.
    /// </summary>
    public const int MaxAttempts = 5;

    public const int MaxErrorLength = 2000;

    /// <summary>
    /// The delay before the first retry. It doubles with every following failed attempt.
    /// </summary>
    public static readonly TimeSpan BaseRetryDelay = TimeSpan.FromSeconds(30);

    private OutboundNotification() { }

    public NotificationChannel Channel { get; private set; }

    /// <summary>
    /// The channel-specific address, e.g. an email address.
    /// </summary>
    public string Recipient { get; private set; } = null!;

    /// <summary>
    /// Selects the renderer that turns the payload into a message.
    /// </summary>
    public string TemplateKey { get; private set; } = null!;

    /// <summary>
    /// The id of the entity that caused the notification, e.g. an order.
    /// </summary>
    public long SourceId { get; private set; }

    /// <summary>
    /// The JSON data the template is rendered from.
    /// </summary>
    public string Payload { get; private set; } = null!;

    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;

    public int Attempts { get; private set; }

    public DateTimeOffset NextAttemptAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }

    public string? Error { get; private set; }

    public static OutboundNotification Create(
        NotificationChannel channel,
        string recipient,
        string templateKey,
        long sourceId,
        string payload,
        DateTimeOffset now
    ) =>
        new()
        {
            Channel = channel,
            Recipient = recipient,
            TemplateKey = templateKey,
            SourceId = sourceId,
            Payload = payload,
            CreatedAt = now,
            NextAttemptAt = now,
        };

    /// <summary>
    /// Records that the provider accepted the notification.
    /// </summary>
    /// <exception cref="DomainInvariantException">The notification is not pending.</exception>
    public void MarkSent(DateTimeOffset now)
    {
        EnsurePending();

        Attempts++;
        Status = NotificationStatus.Sent;
        SentAt = now;
        Error = null;
    }

    /// <summary>
    /// Records a failure that may go away on its own. Schedules a retry with exponential backoff,
    /// or gives up once <see cref="MaxAttempts"/> is reached.
    /// </summary>
    /// <exception cref="DomainInvariantException">The notification is not pending.</exception>
    public void RecordTransientFailure(string error, DateTimeOffset now)
    {
        EnsurePending();

        Attempts++;
        Error = TruncateError(error);

        if (Attempts >= MaxAttempts)
        {
            Status = NotificationStatus.Failed;
            return;
        }

        NextAttemptAt = now + BaseRetryDelay * Math.Pow(2, Attempts - 1);
    }

    /// <summary>
    /// Records a failure that retrying cannot fix, e.g. a rejected recipient address, and gives up.
    /// </summary>
    /// <exception cref="DomainInvariantException">The notification is not pending.</exception>
    public void RecordPermanentFailure(string error)
    {
        EnsurePending();

        Attempts++;
        Status = NotificationStatus.Failed;
        Error = TruncateError(error);
    }

    private void EnsurePending()
    {
        if (Status != NotificationStatus.Pending)
        {
            throw new DomainInvariantException($"Notification {Id} is {Status} and cannot be delivered again.");
        }
    }

    private static string TruncateError(string error) =>
        error.Length > MaxErrorLength ? error[..MaxErrorLength] : error;
}
