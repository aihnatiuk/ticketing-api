using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Notification.Module.Delivery;

/// <summary>
/// Polls for due notifications and delivers them through <see cref="NotificationDispatchService"/>.
/// </summary>
internal sealed class NotificationDispatcher(IServiceScopeFactory scopeFactory, ILogger<NotificationDispatcher> logger)
    : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan FailureDelay = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay = PollInterval;

            try
            {
                await using AsyncServiceScope scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<NotificationDispatchService>();

                bool mayHaveMore = await service.DispatchNextAsync(stoppingToken);
                if (mayHaveMore)
                {
                    continue;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Dispatching notifications failed");
                delay = FailureDelay;
            }

            await Task.Delay(delay, stoppingToken);
        }
    }
}
