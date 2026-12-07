using System.Diagnostics;

namespace BuildingBlocks.Tests.Utils;

public static class Eventually
{
    public static async Task AssertAsync(
        Func<CancellationToken, Task> assertion,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null,
        TimeSpan? pollInterval = null
    )
    {
        TimeSpan effectiveTimeout = timeout ?? TimeSpan.FromSeconds(20);
        TimeSpan interval = pollInterval ?? TimeSpan.FromMilliseconds(200);

        if (Debugger.IsAttached)
        {
            effectiveTimeout = Timeout.InfiniteTimeSpan;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(effectiveTimeout);
        Exception? lastException = null;

        while (true)
        {
            try
            {
                await assertion.Invoke(cts.Token);
                return;
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                lastException = exception;
            }

            try
            {
                await Task.Delay(interval, cts.Token);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        throw new TimeoutException($"Assertion not met within {effectiveTimeout}.", lastException);
    }
}
