namespace Scorecard.Api.Health;

/// <summary>
/// Is the database reachable within 2 seconds (spec 0001, Req 7)? Any failure or a slower answer is "unavailable";
/// the reason goes to the log only, never into the response (AC-2).
/// </summary>
internal sealed partial class DatabaseHealthCheck(
    Func<CancellationToken, Task<bool>> canConnect,
    TimeProvider timeProvider,
    ILogger<DatabaseHealthCheck> logger)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken)
    {
        using var probeCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var probe = Probe(probeCancellation.Token);
        var deadline = Task.Delay(Timeout, timeProvider, probeCancellation.Token);

        var first = await Task.WhenAny(probe, deadline).ConfigureAwait(false);
        if (first != probe)
        {
            await probeCancellation.CancelAsync().ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            LogTimeout(logger, Timeout.TotalSeconds);
            return false;
        }

        await probeCancellation.CancelAsync().ConfigureAwait(false);
        return await probe.ConfigureAwait(false);
    }

    private async Task<bool> Probe(CancellationToken cancellationToken)
    {
        try
        {
            return await canConnect(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
#pragma warning disable CA1031 // Any failure means "unavailable"; the detail goes to the log only.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            LogFailure(logger, exception);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database did not answer within {Seconds} s")]
    private static partial void LogTimeout(ILogger logger, double seconds);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Database health check failed")]
    private static partial void LogFailure(ILogger logger, Exception exception);
}
