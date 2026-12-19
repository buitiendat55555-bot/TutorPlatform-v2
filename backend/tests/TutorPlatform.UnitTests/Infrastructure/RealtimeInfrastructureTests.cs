using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Realtime;

namespace TutorPlatform.UnitTests.Infrastructure;

public class RealtimeContractTests
{
    public static TheoryData<RealtimeHub, Type> HubClients =>
        new()
        {
            { RealtimeHub.Chat, typeof(IChatHubClient) },
            { RealtimeHub.Notifications, typeof(INotificationHubClient) },
            { RealtimeHub.Classroom, typeof(IClassroomHubClient) },
            { RealtimeHub.QuizBattle, typeof(IQuizBattleHubClient) },
            { RealtimeHub.ClassroomGuest, typeof(IGuestClassroomHubClient) },
        };

    private static IEnumerable<RealtimeEvent> AllEvents() =>
        typeof(RealtimeEvents)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (RealtimeEvent)f.GetValue(null)!);

    [Theory]
    [MemberData(nameof(HubClients))]
    public void TypedClientMethods_MatchEventNamesOfTheirHub(RealtimeHub hub, Type client)
    {
        var methods = client.GetMethods().Select(m => m.Name).Order(StringComparer.Ordinal);
        var events = AllEvents()
            .Where(e => e.Hub == hub)
            .Select(e => e.Name)
            .Order(StringComparer.Ordinal);

        methods.ShouldBe(events);
    }

    [Fact]
    public void EveryEventName_IsUsedByExactlyOneEvent()
    {
        var names = typeof(RealtimeEventNames)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (string)f.GetRawConstantValue()!)
            .ToList();

        AllEvents().Select(e => e.Name).ShouldBe(names, ignoreOrder: true);
    }

    [Fact]
    public void HubPaths_AreUnderJwtQueryPrefix()
    {
        foreach (
            var path in new[]
            {
                ChatHub.Path,
                NotificationHub.Path,
                ClassroomHub.Path,
                QuizBattleHub.Path,
            }
        )
        {
            path.ShouldStartWith(AuthServiceCollectionExtensions.HubPathPrefix + "/");
        }
    }
}

public class InMemoryPresenceTrackerTests
{
    private readonly InMemoryPresenceTracker _tracker = new();
    private readonly Guid _user = Guid.CreateVersion7();

    [Fact]
    public void CountsConnectionsPerHub_AndReportsFirstAndLast()
    {
        _tracker.Connected(RealtimeHub.Chat, _user, "c1").ShouldBeTrue();
        _tracker.Connected(RealtimeHub.Chat, _user, "c2").ShouldBeFalse();
        _tracker.Connected(RealtimeHub.Chat, _user, "c2").ShouldBeFalse();
        _tracker.ConnectionCount(RealtimeHub.Chat, _user).ShouldBe(2);
        _tracker.IsConnected(RealtimeHub.Notifications, _user).ShouldBeFalse();

        _tracker.Disconnected(RealtimeHub.Chat, _user, "c1").ShouldBeFalse();
        _tracker.Disconnected(RealtimeHub.Chat, _user, "c2").ShouldBeTrue();
        _tracker.IsConnected(RealtimeHub.Chat, _user).ShouldBeFalse();
        _tracker.Disconnected(RealtimeHub.Chat, _user, "c2").ShouldBeFalse();
    }

    [Fact]
    public void TryConnect_CapsConnectionsPerUserPerHub()
    {
        var tracker = new InMemoryPresenceTracker(maxConnectionsPerUser: 2);
        var other = Guid.CreateVersion7();

        tracker.TryConnect(RealtimeHub.Chat, _user, "c1").ShouldBeTrue();
        tracker.TryConnect(RealtimeHub.Chat, _user, "c2").ShouldBeTrue();
        tracker.TryConnect(RealtimeHub.Chat, _user, "c3").ShouldBeFalse();
        // Kết nối đã có: gọi lại vẫn được; hub khác và người khác có trần riêng.
        tracker.TryConnect(RealtimeHub.Chat, _user, "c2").ShouldBeTrue();
        tracker.TryConnect(RealtimeHub.Classroom, _user, "k1").ShouldBeTrue();
        tracker.TryConnect(RealtimeHub.Chat, other, "o1").ShouldBeTrue();
        tracker.ConnectionCount(RealtimeHub.Chat, _user).ShouldBe(2);

        tracker.Disconnected(RealtimeHub.Chat, _user, "c1");
        tracker.TryConnect(RealtimeHub.Chat, _user, "c3").ShouldBeTrue();
        Should.Throw<ArgumentOutOfRangeException>(() => new InMemoryPresenceTracker(0));
    }
}

public class PostCommitActionsTests
{
    [Fact]
    public async Task Flush_RunsInOrderOnce_AndIsolatesFailures()
    {
        var actions = new PostCommitActions();
        var log = new List<int>();
        actions.Enqueue(_ =>
        {
            log.Add(1);
            return Task.CompletedTask;
        });
        actions.Enqueue(_ => throw new InvalidOperationException("lỗi gửi"));
        actions.Enqueue(_ =>
        {
            log.Add(3);
            return Task.CompletedTask;
        });

        await actions.FlushAsync(NullLogger.Instance, TestContext.Current.CancellationToken);
        await actions.FlushAsync(NullLogger.Instance, TestContext.Current.CancellationToken);

        log.ShouldBe([1, 3]);
        actions.Count.ShouldBe(0);
    }

    [Fact]
    public async Task Discard_DropsPendingActions()
    {
        var actions = new PostCommitActions();
        var ran = false;
        actions.Enqueue(_ =>
        {
            ran = true;
            return Task.CompletedTask;
        });

        actions.Discard();
        await actions.FlushAsync(NullLogger.Instance, TestContext.Current.CancellationToken);

        ran.ShouldBeFalse();
    }
}
