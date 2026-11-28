using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>Đồng hồ giải lao và thả cảm xúc trong phòng học (Đợt 1): quyền theo vai trò, kiểm hợp lệ, tần suất, trạng thái.</summary>
public class ClassroomInteractiveTests
{
    private static readonly DateTimeOffset Until = DomainTestData.Now.AddHours(2);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new(DomainTestData.Now);
    private readonly WhiteboardStore _store = new();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ClassroomRateLimiter _limiter;
    private readonly Guid _session = Guid.NewGuid();
    private readonly ClassroomParticipantDto _student = new(Guid.NewGuid(), "Học viên");
    private readonly ClassroomParticipantDto _tutor = new(Guid.NewGuid(), "Gia sư");

    public ClassroomInteractiveTests()
    {
        _limiter = new ClassroomRateLimiter(ClassroomSettings.Default, _time);
        _store.Join(_session, Until, "s1", _student, []);
        _store.Join(_session, Until, "t1", _tutor, []);
        _store.RememberTutor(_session, _tutor.UserId);
    }

    private void As(ClassroomParticipantDto who) => _currentUser.UserId.Returns(who.UserId);

    private ClassroomRoomGuard Guard() =>
        new(_store, _limiter, new FakeAvailability(), _currentUser, _time);

    private Task<TutorPlatform.Application.Common.Results.Result<BreakTimerDto>> SetTimer(
        string connection,
        BreakTimerRequest? request
    ) =>
        new SetBreakTimerCommandHandler(Guard(), _store, _time)
            .Handle(new SetBreakTimerCommand(_session, connection, request), Ct)
            .AsTask();

    private Task<TutorPlatform.Application.Common.Results.Result<ReactionDto>> React(
        string connection,
        string kind
    ) =>
        new SendReactionCommandHandler(Guard(), _store, _time)
            .Handle(new SendReactionCommand(_session, connection, kind), Ct)
            .AsTask();

    [Fact]
    public async Task BreakTimer_TutorStarts_StateKept_StopClears()
    {
        As(_tutor);
        var started = await SetTimer("t1", new BreakTimerRequest(25, 5));

        started.IsSuccess.ShouldBeTrue();
        started.Value.ShouldBe(
            new BreakTimerDto(
                _session,
                true,
                25,
                5,
                DomainTestData.Now,
                _tutor.UserId,
                DomainTestData.Now,
                Revision: 1
            )
        );
        _store
            .BreakTimerOf(_session)
            .ShouldBe(new BreakTimerState(25, 5, DomainTestData.Now, _tutor.UserId));

        _time.Advance(TimeSpan.FromSeconds(2));
        var stopped = await SetTimer("t1", null);
        stopped.Value.Running.ShouldBeFalse();
        // Số hiệu tăng dần: client bỏ gói đến trễ có số hiệu nhỏ hơn.
        stopped.Value.Revision.ShouldBe(2);
        stopped.Value.StartedAt.ShouldBeNull();
        stopped.Value.StudyMinutes.ShouldBe(BreakTimerDto.DefaultStudyMinutes);
        _store.BreakTimerOf(_session).ShouldBeNull();
    }

    [Fact]
    public async Task BreakTimer_StudentCannotSet_NotJoinedCannotSet()
    {
        As(_student);
        (await SetTimer("s1", new BreakTimerRequest(25, 5))).Error.ShouldBe(
            ClassroomErrors.TutorOnly
        );
        (await SetTimer("s1", null)).Error.ShouldBe(ClassroomErrors.TutorOnly);

        As(_tutor);
        (await SetTimer("khong-co", new BreakTimerRequest(25, 5))).Error.ShouldBe(
            ClassroomErrors.NotJoined
        );
        _store.BreakTimerOf(_session).ShouldBeNull();
    }

    [Fact]
    public async Task BreakTimer_RateLimited_TwoPerSecond()
    {
        As(_tutor);
        (await SetTimer("t1", new BreakTimerRequest(25, 5))).IsSuccess.ShouldBeTrue();
        (await SetTimer("t1", null)).IsSuccess.ShouldBeTrue();
        (await SetTimer("t1", new BreakTimerRequest(25, 5))).Error.ShouldBe(
            ClassroomErrors.RateLimited
        );
        _time.Advance(TimeSpan.FromSeconds(1));
        (await SetTimer("t1", new BreakTimerRequest(25, 5))).IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData(25, 5, true)]
    [InlineData(1, 1, true)]
    [InlineData(120, 60, true)]
    [InlineData(0, 5, false)]
    [InlineData(121, 5, false)]
    [InlineData(25, 0, false)]
    [InlineData(25, 61, false)]
    public void BreakTimer_Validator_Ranges(int study, int rest, bool valid) =>
        new SetBreakTimerCommandValidator()
            .Validate(new SetBreakTimerCommand(_session, "t1", new BreakTimerRequest(study, rest)))
            .IsValid.ShouldBe(valid);

    [Fact]
    public void BreakTimer_Validator_StopNeedsNoRequest() =>
        new SetBreakTimerCommandValidator()
            .Validate(new SetBreakTimerCommand(_session, "t1", null))
            .IsValid.ShouldBeTrue();

    [Fact]
    public async Task Reaction_StudentSendsAnyKind_TutorOnlyLowersHand()
    {
        As(_student);
        foreach (var kind in ClassroomReactionKinds.All)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            var sent = await React("s1", kind);
            sent.IsSuccess.ShouldBeTrue();
            sent.Value.ShouldBe(
                new ReactionDto(_session, _student.UserId, kind, _time.GetUtcNow())
            );
        }

        As(_tutor);
        (await React("t1", ClassroomReactionKinds.LowerHand)).IsSuccess.ShouldBeTrue();
        (await React("t1", ClassroomReactionKinds.Understood)).Error.ShouldBe(
            ClassroomErrors.ReactionNotAllowed
        );
        (await React("t1", ClassroomReactionKinds.RaiseHand)).Error.ShouldBe(
            ClassroomErrors.ReactionNotAllowed
        );
    }

    [Fact]
    public async Task Reaction_RateLimited_ThreePerSecond_AndRequiresJoin()
    {
        As(_student);
        for (var i = 0; i < ClassroomRateLimiter.ReactionEventsPerSecond; i++)
        {
            (await React("s1", ClassroomReactionKinds.Understood)).IsSuccess.ShouldBeTrue();
        }

        (await React("s1", ClassroomReactionKinds.Understood)).Error.ShouldBe(
            ClassroomErrors.RateLimited
        );
        (await React("khong-co", ClassroomReactionKinds.Understood)).Error.ShouldBe(
            ClassroomErrors.NotJoined
        );
    }

    [Theory]
    [InlineData("understood", true)]
    [InlineData("slow_down", true)]
    [InlineData("raise_hand", true)]
    [InlineData("lower_hand", true)]
    [InlineData("UNDERSTOOD", false)]
    [InlineData("<script>", false)]
    [InlineData(null, false)]
    public void Reaction_Validator_Kinds(string? kind, bool valid) =>
        new SendReactionCommandValidator()
            .Validate(new SendReactionCommand(_session, "s1", kind))
            .IsValid.ShouldBe(valid);

    [Fact]
    public void Lecture_RecordingFlag_OnlyForJoinedConnection_GoneWithRoom()
    {
        _store.LectureRecordingOf(_session).ShouldBeFalse();
        _store.SetLectureRecording("x", _session, true).ShouldBeFalse();
        _store.SetLectureRecording("t1", _session, true).ShouldBeTrue();
        _store.LectureRecordingOf(_session).ShouldBeTrue();
        _store.Leave("s1");
        _store.Leave("t1");
        _store.TryRemoveIdle(_session).ShouldBeTrue();
        _store.LectureRecordingOf(_session).ShouldBeFalse();
    }

    [Fact]
    public void LectureChannel_Full_RejectsInsteadOfBlocking()
    {
        var channel = new LectureChunkChannel();
        var chunk = new LectureChunk(
            _session,
            _tutor.UserId,
            DomainTestData.Now,
            DomainTestData.Now.AddSeconds(15),
            new byte[2]
        );
        for (var i = 0; i < LectureChunkChannel.Capacity; i++)
        {
            channel.TryEnqueue(chunk).ShouldBeTrue();
        }

        channel.TryEnqueue(chunk).ShouldBeFalse();
    }

    [Fact]
    public void Store_TimerGoneWhenRoomRemoved_JoinedStateCarriesTimer()
    {
        _store
            .SetBreakTimer(
                "t1",
                _session,
                new BreakTimerState(25, 5, DomainTestData.Now, _tutor.UserId)
            )
            .ShouldBe(1);
        _store.SetBreakTimer("x", _session, null).ShouldBeNull();
        _store.SetBreakTimer("t1", _session, null).ShouldBe(2);
        _store.BreakTimerRevisionOf(_session).ShouldBe(2);
        _store
            .SetBreakTimer(
                "t1",
                _session,
                new BreakTimerState(25, 5, DomainTestData.Now, _tutor.UserId)
            )
            .ShouldBe(3);
        _store.BreakTimerOf(_session).ShouldNotBeNull();

        _store.Leave("s1");
        _store.Leave("t1");
        _store.TryRemoveIdle(_session).ShouldBeTrue();
        _store.BreakTimerOf(_session).ShouldBeNull();
        _store.TutorOf(_session).ShouldBeNull();
    }
}

public class LectureSamplingTests
{
    [Fact]
    public void Short_JoinedAsIs() =>
        TutorPlatform
            .Application.Ai.Study.SessionSourceCollector.SampleLecture(["một", "hai"])
            .ShouldBe("một hai");

    [Fact]
    public void Long_SampledEvenly_KeepsFirstAndLast_UnderCap()
    {
        var segments = Enumerable
            .Range(0, 400)
            .Select(i => $"đoạn {i:D3} " + new string('x', 40))
            .ToList();
        var sampled = TutorPlatform.Application.Ai.Study.SessionSourceCollector.SampleLecture(
            segments
        );

        sampled.Length.ShouldBeLessThanOrEqualTo(
            TutorPlatform.Application.Ai.Study.SessionSourceCollector.MaxLectureChars
        );
        sampled.ShouldStartWith("đoạn 000");
        sampled.ShouldContain("đoạn 399");
        sampled.ShouldContain("đoạn 2");
    }
}
