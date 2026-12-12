using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Scorecard.Api.Health;
using Scorecard.Api.Tests.Infrastructure;

namespace Scorecard.Api.Tests.Health;

/// <summary>AC-2 (timeout half): a database slower than 2 seconds counts as unavailable. Clock is fake; no database.</summary>
public sealed class DatabaseHealthCheckTests
{
    private readonly FakeTimeProvider _clock = new(ApiFactory.Now);

    [Fact]
    public async Task Check_SlowerThanTwoSeconds_IsUnavailable()
    {
        var probeCancelled = false;
        var never = new TaskCompletionSource<bool>();
        var check = Create(token =>
        {
            token.Register(() => probeCancelled = true);
            return never.Task;
        });

        var result = check.IsAvailableAsync(TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromSeconds(2));

        // Bounded wait (real time): a timeout above 2 s must fail this test, not hang it (verify L-1).
        Assert.False(await result.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.True(probeCancelled, "the slow probe is cancelled, not left running");
    }

    [Fact]
    public async Task Check_AnswerBeforeTwoSeconds_IsAvailable()
    {
        var answer = new TaskCompletionSource<bool>();
        var check = Create(_ => answer.Task);

        var result = check.IsAvailableAsync(TestContext.Current.CancellationToken);
        _clock.Advance(TimeSpan.FromMilliseconds(1999));
        Assert.False(result.IsCompleted, "still waiting at 1.999 s");
        answer.SetResult(true);

        Assert.True(await result);
    }

    [Fact]
    public async Task Check_ProbeThrows_IsUnavailable()
    {
        var check = Create(_ => throw new InvalidOperationException("connection refused: host=db.internal"));

        Assert.False(await check.IsAvailableAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Check_ProbeSaysNo_IsUnavailable()
    {
        var check = Create(_ => Task.FromResult(false));

        Assert.False(await check.IsAvailableAsync(TestContext.Current.CancellationToken));
    }

    private DatabaseHealthCheck Create(Func<CancellationToken, Task<bool>> probe) =>
        new(probe, _clock, NullLogger<DatabaseHealthCheck>.Instance);
}
