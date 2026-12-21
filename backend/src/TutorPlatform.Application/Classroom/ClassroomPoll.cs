using Mediator;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Bình chọn nhanh trong lớp (Đợt 17): gia sư mở một câu hỏi 2–4 lựa chọn, học viên và khách (mã QR) bấm chọn — đổi
/// được trong lúc còn mở —, biểu đồ cập nhật trực tiếp trên app, trang khách và máy chiếu. Mỗi buổi một bình chọn hiện
/// hành (mở cái mới thì thay cái cũ). Ẩn danh, nằm trong bộ nhớ như hỏi đáp.
/// </summary>
public static class PollRules
{
    public const int QuestionMinLength = 3;
    public const int QuestionMaxLength = 120;
    public const int OptionMaxLength = 60;
    public const int MinOptions = 2;
    public const int MaxOptions = 4;

    /// <summary>Chuẩn hoá câu hỏi + lựa chọn; sai số lượng/độ dài, lựa chọn trùng nhau hay ký tự điều khiển ⇒ <c>null</c>.</summary>
    public static (string Question, IReadOnlyList<string> Options)? Normalize(
        string? question,
        IReadOnlyList<string?>? options
    )
    {
        var q = Clean(question, QuestionMinLength, QuestionMaxLength);
        if (q is null || options is null || options.Count is < MinOptions or > MaxOptions)
        {
            return null;
        }

        var cleaned = options.Select(o => Clean(o, 1, OptionMaxLength)).ToList();
        if (
            cleaned.Any(o => o is null)
            || cleaned.Distinct(StringComparer.OrdinalIgnoreCase).Count() != cleaned.Count
        )
        {
            return null;
        }

        return (q, cleaned.Select(o => o!).ToList());
    }

    private static string? Clean(string? text, int min, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var collapsed = string.Join(
            ' ',
            text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        return
            collapsed.Length < min
            || collapsed.Length > max
            || collapsed.Any(c =>
                char.IsControl(c)
                || char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format
            )
            ? null
            : collapsed;
    }
}

public sealed record PollOptionDto(int Index, string Text, int Votes);

/// <summary>Bình chọn hiện hành — sự kiện <c>PollChanged</c>/<c>GuestPollChanged</c> (không có ai chọn gì).</summary>
public sealed record PollDto(
    Guid SessionId,
    Guid PollId,
    string Question,
    IReadOnlyList<PollOptionDto> Options,
    int TotalVotes,
    bool Closed,
    DateTimeOffset CreatedAt
);

/// <summary>Bình chọn cho một người: bình chọn hiện hành (có thể <c>null</c>) + lựa chọn của chính người đó.</summary>
public sealed record PollStateDto(Guid SessionId, PollDto? Poll, int? MyVote);

/// <summary>Kho bình chọn (singleton, trong bộ nhớ).</summary>
public interface IClassroomPollStore
{
    PollDto Start(
        Guid sessionId,
        string question,
        IReadOnlyList<string> options,
        DateTimeOffset now
    );

    /// <summary>Chọn (đổi được khi còn mở). Sai id/đã đóng/sai chỉ số ⇒ lỗi tương ứng.</summary>
    PollVoteStatus Vote(Guid sessionId, Guid pollId, Guid voterKey, int index, DateTimeOffset now);

    bool Close(Guid sessionId, Guid pollId, DateTimeOffset now);

    PollStateDto State(Guid sessionId, Guid viewerKey, DateTimeOffset now);
}

public enum PollVoteStatus
{
    Voted = 0,
    NotFound = 1,
    Closed = 2,
}

/// <inheritdoc />
public sealed class ClassroomPollStore : IClassroomPollStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Poll> _polls = [];

    private sealed class Poll
    {
        public required Guid Id { get; init; }
        public required string Question { get; init; }
        public required IReadOnlyList<string> Options { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
        public Dictionary<Guid, int> Votes { get; } = [];
        public bool Closed { get; set; }
        public DateTimeOffset LastActivity { get; set; }
    }

    public PollDto Start(
        Guid sessionId,
        string question,
        IReadOnlyList<string> options,
        DateTimeOffset now
    )
    {
        lock (_gate)
        {
            PurgeLocked(now);
            var poll = new Poll
            {
                Id = Guid.CreateVersion7(now),
                Question = question,
                Options = options,
                CreatedAt = now,
                LastActivity = now,
            };
            _polls[sessionId] = poll;
            return ToDto(sessionId, poll);
        }
    }

    public PollVoteStatus Vote(
        Guid sessionId,
        Guid pollId,
        Guid voterKey,
        int index,
        DateTimeOffset now
    )
    {
        lock (_gate)
        {
            PurgeLocked(now);
            if (
                !_polls.TryGetValue(sessionId, out var poll)
                || poll.Id != pollId
                || index < 0
                || index >= poll.Options.Count
            )
            {
                return PollVoteStatus.NotFound;
            }

            if (poll.Closed)
            {
                return PollVoteStatus.Closed;
            }

            poll.Votes[voterKey] = index;
            poll.LastActivity = now;
            return PollVoteStatus.Voted;
        }
    }

    public bool Close(Guid sessionId, Guid pollId, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            if (!_polls.TryGetValue(sessionId, out var poll) || poll.Id != pollId)
            {
                return false;
            }

            poll.Closed = true;
            poll.LastActivity = now;
            return true;
        }
    }

    public PollStateDto State(Guid sessionId, Guid viewerKey, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            if (!_polls.TryGetValue(sessionId, out var poll))
            {
                return new PollStateDto(sessionId, null, null);
            }

            return new PollStateDto(
                sessionId,
                ToDto(sessionId, poll),
                poll.Votes.TryGetValue(viewerKey, out var mine) ? mine : null
            );
        }
    }

    private static PollDto ToDto(Guid sessionId, Poll poll)
    {
        var counts = new int[poll.Options.Count];
        foreach (var index in poll.Votes.Values)
        {
            counts[index]++;
        }

        return new PollDto(
            sessionId,
            poll.Id,
            poll.Question,
            [.. poll.Options.Select((text, i) => new PollOptionDto(i, text, counts[i]))],
            poll.Votes.Count,
            poll.Closed,
            poll.CreatedAt
        );
    }

    private void PurgeLocked(DateTimeOffset now)
    {
        foreach (
            var stale in _polls
                .Where(p => now - p.Value.LastActivity > QnaRules.IdleExpiry)
                .Select(p => p.Key)
                .ToList()
        )
        {
            _polls.Remove(stale);
        }
    }
}

/// <summary>Logic chung cho học viên/gia sư (hub phòng học) và khách — handler chỉ lo xác thực.</summary>
public sealed class ClassroomPollService(
    IClassroomPollStore store,
    IModerationData moderation,
    TimeProvider time
)
{
    public Result<PollStateDto> Start(
        QnaActor actor,
        string? question,
        IReadOnlyList<string?>? options
    )
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (!actor.IsTutor)
        {
            return ClassroomErrors.PollTutorOnly;
        }

        if (
            PollRules.Normalize(question, options) is not { } poll
            || moderation.Blocked.Contains(poll.Question)
            || poll.Options.Any(moderation.Blocked.Contains)
        )
        {
            return ClassroomErrors.PollInvalid;
        }

        var now = time.GetUtcNow();
        store.Start(actor.SessionId, poll.Question, poll.Options, now);
        return store.State(actor.SessionId, actor.Key, now);
    }

    public Result<PollStateDto> Vote(QnaActor actor, Guid pollId, int index)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IsTutor)
        {
            return ClassroomErrors.PollStudentsOnly;
        }

        var now = time.GetUtcNow();
        return store.Vote(actor.SessionId, pollId, actor.Key, index, now) switch
        {
            PollVoteStatus.Voted => store.State(actor.SessionId, actor.Key, now),
            PollVoteStatus.Closed => ClassroomErrors.PollClosed,
            _ => ClassroomErrors.PollNotFound,
        };
    }

    public Result<PollStateDto> Close(QnaActor actor, Guid pollId)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (!actor.IsTutor)
        {
            return ClassroomErrors.PollTutorOnly;
        }

        var now = time.GetUtcNow();
        return store.Close(actor.SessionId, pollId, now)
            ? store.State(actor.SessionId, actor.Key, now)
            : ClassroomErrors.PollNotFound;
    }

    public PollStateDto State(QnaActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return store.State(actor.SessionId, actor.Key, time.GetUtcNow());
    }
}

/// <summary>Gia sư mở bình chọn mới (thay bình chọn đang có).</summary>
public sealed record StartPollCommand(
    Guid SessionId,
    string ConnectionId,
    string? Question,
    IReadOnlyList<string?>? Options
) : ICommand<Result<PollStateDto>>;

public sealed class StartPollCommandHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomPollService polls
) : ICommandHandler<StartPollCommand, Result<PollStateDto>>
{
    public async ValueTask<Result<PollStateDto>> Handle(
        StartPollCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = await resolver.ResolveAsync(
            command.SessionId,
            command.ConnectionId,
            cancellationToken
        );
        return actor.IsSuccess
            ? polls.Start(actor.Value, command.Question, command.Options)
            : actor.Error;
    }
}

public sealed record VotePollCommand(Guid SessionId, string ConnectionId, Guid PollId, int Index)
    : ICommand<Result<PollStateDto>>;

public sealed class VotePollCommandHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomPollService polls
) : ICommandHandler<VotePollCommand, Result<PollStateDto>>
{
    public async ValueTask<Result<PollStateDto>> Handle(
        VotePollCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = await resolver.ResolveAsync(
            command.SessionId,
            command.ConnectionId,
            cancellationToken
        );
        return actor.IsSuccess
            ? polls.Vote(actor.Value, command.PollId, command.Index)
            : actor.Error;
    }
}

public sealed record ClosePollCommand(Guid SessionId, string ConnectionId, Guid PollId)
    : ICommand<Result<PollStateDto>>;

public sealed class ClosePollCommandHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomPollService polls
) : ICommandHandler<ClosePollCommand, Result<PollStateDto>>
{
    public async ValueTask<Result<PollStateDto>> Handle(
        ClosePollCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = await resolver.ResolveAsync(
            command.SessionId,
            command.ConnectionId,
            cancellationToken
        );
        return actor.IsSuccess ? polls.Close(actor.Value, command.PollId) : actor.Error;
    }
}

public sealed record GetPollQuery(Guid SessionId, string ConnectionId)
    : IQuery<Result<PollStateDto>>;

public sealed class GetPollQueryHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomPollService polls
) : IQueryHandler<GetPollQuery, Result<PollStateDto>>
{
    public async ValueTask<Result<PollStateDto>> Handle(
        GetPollQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var actor = await resolver.ResolveAsync(
            query.SessionId,
            query.ConnectionId,
            cancellationToken
        );
        return actor.IsSuccess ? polls.State(actor.Value) : actor.Error;
    }
}

/// <summary>Khách chọn (vé máy chiếu bị từ chối ở <see cref="GuestQnaActorResolver"/>).</summary>
public sealed record GuestVotePollCommand(string? Token, Guid PollId, int Index)
    : ICommand<Result<PollStateDto>>;

public sealed class GuestVotePollCommandHandler(
    GuestQnaActorResolver resolver,
    ClassroomPollService polls
) : ICommandHandler<GuestVotePollCommand, Result<PollStateDto>>
{
    public ValueTask<Result<PollStateDto>> Handle(
        GuestVotePollCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = resolver.Resolve(command.Token);
        return ValueTask.FromResult(
            actor.IsSuccess
                ? polls.Vote(actor.Value, command.PollId, command.Index)
                : Result<PollStateDto>.Failure(actor.Error)
        );
    }
}
