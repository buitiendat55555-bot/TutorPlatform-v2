using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.UnitTests.Application.Jobs;

/// <summary>Job nền: lỗi một phần tử không dừng lô; phần tử lỗi liên tiếp bị tạm bỏ qua rồi được thử lại.</summary>
public class JobFailureTrackerTests
{
    private const string Job = "TestJob";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new(DateTimeOffset.UnixEpoch);

    [Fact]
    public async Task ProcessAsync_ExceptionAndFailureResult_LoggedAndContinues_CountsOnlyDone()
    {
        var tracker = new JobFailureTracker(_time);
        Guid[] ids = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
        var visited = new List<Guid>();

        var done = await tracker.ProcessAsync(
            Job,
            ids,
            id => id,
            (id, _) =>
            {
                visited.Add(id);
                return id == ids[0] ? throw new InvalidOperationException("hỏng")
                    : id == ids[1] ? Task.FromResult(Result<bool>.Failure(Error.Conflict("x", "y")))
                    : Task.FromResult<Result<bool>>(id == ids[2]);
            },
            NullLogger.Instance,
            Ct
        );

        done.ShouldBe(1);
        visited.ShouldBe(ids);
        tracker.FailureCount(Job, ids[0]).ShouldBe(1);
        tracker.FailureCount(Job, ids[1]).ShouldBe(1);
        tracker.FailureCount(Job, ids[2]).ShouldBe(0);
    }

    [Fact]
    public void Skipped_AfterMaxConsecutiveFailures_UntilCooldown_SuccessClears()
    {
        var tracker = new JobFailureTracker(_time);
        var id = Guid.NewGuid();
        for (var i = 1; i < JobFailureTracker.MaxConsecutiveFailures; i++)
        {
            tracker.RecordFailure(Job, id);
        }

        tracker.Skipped(Job).ShouldBeEmpty();
        tracker.RecordFailure(Job, id);
        tracker.Skipped(Job).ShouldBe([id]);
        tracker.Skipped("OtherJob").ShouldBeEmpty();

        _time.Advance(JobFailureTracker.Cooldown);
        tracker.Skipped(Job).ShouldBeEmpty();

        tracker.RecordFailure(Job, id);
        tracker.Skipped(Job).ShouldBe([id]);
        tracker.RecordSuccess(Job, id);
        tracker.Skipped(Job).ShouldBeEmpty();
        tracker.FailureCount(Job, id).ShouldBe(0);
    }

    [Fact]
    public async Task ProcessAsync_Cancelled_Rethrows()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() =>
            new JobFailureTracker(_time).ProcessAsync(
                Job,
                [Guid.NewGuid()],
                id => id,
                (_, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    return Task.FromResult<Result<bool>>(true);
                },
                NullLogger.Instance,
                cts.Token
            )
        );
    }
}
