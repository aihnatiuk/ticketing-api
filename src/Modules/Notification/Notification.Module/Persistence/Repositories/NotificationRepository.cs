using BuildingBlocks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Notification.Module.Domain;

namespace Notification.Module.Persistence.Repositories;

internal sealed class NotificationRepository(NotificationDbContext context)
    : BaseRepository<OutboundNotification, long>(context),
        INotificationRepository
{
    public Task<bool> ExistsAsync(
        NotificationChannel channel,
        string templateKey,
        long sourceId,
        CancellationToken cancellationToken = default
    ) =>
        Entities.AnyAsync(
            n => n.Channel == channel && n.TemplateKey == templateKey && n.SourceId == sourceId,
            cancellationToken
        );
}
