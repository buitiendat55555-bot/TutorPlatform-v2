using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Ai.Homework;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Tiến trình "Xin gợi ý từng bước" (Đợt 10): theo chủ yêu cầu, đếm thời gian từng bước, hết hạn và trần số mục.</summary>
public class HomeworkProgressStoreTests
{
    private static readonly Guid User = Guid.NewGuid();

    [Fact]
    public void Start_ThenStages_ReportElapsedPerStage()
    {
        var time = new FakeTimeProvider();
        var store = new HomeworkProgressStore(time);
        var id = Guid.NewGuid();

        store.Start(User, id, fastMode: true);
        time.Advance(TimeSpan.FromSeconds(2));
        store.Set(User, id, HomeworkStage.Planning);
        time.Advance(TimeSpan.FromSeconds(3));

        var dto = store.Get(User, id).ShouldNotBeNull();
        dto.Stage.ShouldBe(HomeworkStage.Planning);
        dto.ElapsedMs.ShouldBe(5000);
        dto.StageElapsedMs.ShouldBe(3000);
        dto.FastMode.ShouldBeTrue();
    }

    [Fact]
    public void SameStageAgain_DoesNotResetStageClock()
    {
        var time = new FakeTimeProvider();
        var store = new HomeworkProgressStore(time);
        var id = Guid.NewGuid();
        store.Start(User, id, fastMode: false);
        store.Set(User, id, HomeworkStage.Writing);
        time.Advance(TimeSpan.FromSeconds(4));

        store.Set(User, id, HomeworkStage.Writing);

        store.Get(User, id)!.StageElapsedMs.ShouldBe(4000);
    }

    [Fact]
    public void OtherUser_OrUnknownId_OrExpired_IsNull()
    {
        var time = new FakeTimeProvider();
        var store = new HomeworkProgressStore(time);
        var id = Guid.NewGuid();
        store.Start(User, id, fastMode: false);

        store.Get(Guid.NewGuid(), id).ShouldBeNull();
        store.Get(User, Guid.NewGuid()).ShouldBeNull();
        store.Set(Guid.NewGuid(), id, HomeworkStage.Done);
        store.Get(User, id)!.Stage.ShouldBe(HomeworkStage.Queued);

        time.Advance(HomeworkProgressStore.Retention + TimeSpan.FromSeconds(1));
        store.Get(User, id).ShouldBeNull();
    }

    [Fact]
    public void Capacity_DropsOldestEntry()
    {
        var time = new FakeTimeProvider();
        var store = new HomeworkProgressStore(time);
        var first = Guid.NewGuid();
        store.Start(User, first, fastMode: false);
        for (var i = 1; i < HomeworkProgressStore.Capacity; i++)
        {
            time.Advance(TimeSpan.FromMilliseconds(1));
            store.Start(User, Guid.NewGuid(), fastMode: false);
        }

        store.Get(User, first).ShouldNotBeNull();
        time.Advance(TimeSpan.FromMilliseconds(1));
        store.Start(User, Guid.NewGuid(), fastMode: false);

        store.Get(User, first).ShouldBeNull();
    }
}
