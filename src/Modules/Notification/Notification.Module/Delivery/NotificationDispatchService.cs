using BuildingBlocks.Domain.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Notification.Module.Domain;
using Notification.Module.Persistence;

namespace Notification.Module.Delivery;

/// <summary>
/// Delivers pending notifications one at a time and records the outcome on the notification.
/// </summary>
internal sealed class NotificationDispatchService(
    NotificationDbContext context,
    IServiceProvider services,
    IEnumerable<INotificationRenderer> renderers,
    TimeProvider timeProvider,
    ILogger<NotificationDispatchService> logger
)
{
    /// <summary>
    /// Delivers the next notification, if there is one.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>true if a notification was processed and there may be more; false if there are no notifications.</returns>
    public async Task<bool> DispatchNextAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();

        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        OutboundNotification? notification = await context
            .OutboundNotifications.FromSql(
                $"""
                SELECT TOP (1) *
                FROM [notification].[OutboundNotifications] WITH (UPDLOCK, ROWLOCK, READPAST)
                WHERE [Status] = {(short)NotificationStatus.Pending} AND [NextAttemptAt] <= {now}
                ORDER BY [NextAttemptAt]
                """
            )
            .FirstOrDefaultAsync(cancellationToken);

        if (notification is null)
        {
            return false;
        }

        Result result = await SendAsync(notification, cancellationToken);

        DateTimeOffset completedAt = timeProvider.GetUtcNow();
        if (result.IsSuccess)
        {
            notification.MarkSent(completedAt);
        }
        else if (result.Error.Type == ErrorType.Transient)
        {
            notification.RecordTransientFailure(result.Error.Description, completedAt);
        }
        else
        {
            notification.RecordPermanentFailure(result.Error.Description);
        }

        if (result.IsFailure)
        {
            logger.LogWarning(
                "Delivery of notification {NotificationId} ({Channel}, {TemplateKey}) failed ({ErrorCode}, attempt {Attempts}): {Error}",
                notification.Id,
                notification.Channel,
                notification.TemplateKey,
                result.Error.Code,
                notification.Attempts,
                result.Error.Description
            );
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private async Task<Result> SendAsync(OutboundNotification notification, CancellationToken cancellationToken)
    {
        INotificationChannel? channel = services.GetKeyedService<INotificationChannel>(notification.Channel);
        if (channel is null)
        {
            return DeliveryErrors.ChannelNotRegistered(notification.Channel);
        }

        INotificationRenderer? renderer = renderers.FirstOrDefault(r => r.TemplateKey == notification.TemplateKey);
        if (renderer is null)
        {
            return DeliveryErrors.RendererNotRegistered(notification.TemplateKey);
        }

        RenderedNotification message;
        try
        {
            message = renderer.Render(notification);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return DeliveryErrors.RenderingFailed(exception.Message);
        }

        try
        {
            return await channel.SendAsync(notification.Recipient, message, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Channels report provider failures through the result. Anything thrown is unexpected, so retry it.
            return DeliveryErrors.ProviderUnavailable(exception.Message);
        }
    }
}
