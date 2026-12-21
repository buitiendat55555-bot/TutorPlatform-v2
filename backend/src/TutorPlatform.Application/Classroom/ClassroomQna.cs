using System.Globalization;
using Mediator;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Hỏi đáp ẩn danh kiểu Slido trong lớp (Đợt 17): học viên và khách (mã QR) gửi câu hỏi, bấm thích để đẩy lên, gia sư
/// đánh dấu "đã trả lời" hoặc ẩn câu không phù hợp. Không lưu tên người hỏi (ẩn danh với mọi người, kể cả gia sư); chỉ
/// giữ khoá người hỏi trong bộ nhớ để giới hạn tần suất. Nằm trong bộ nhớ như kiểm tra nhanh — hết buổi là hết.
/// </summary>
public static class QnaRules
{
    public const int TextMinLength = 3;
    public const int TextMaxLength = 200;

    /// <summary>Số câu tối đa mỗi buổi (chặn spam tràn bộ nhớ).</summary>
    public const int MaxQuestions = 100;

    /// <summary>Khoảng tối thiểu giữa hai câu hỏi của một người.</summary>
    public static readonly TimeSpan AskCooldown = TimeSpan.FromSeconds(10);

    /// <summary>Buổi không có hoạt động quá lâu thì dọn khỏi bộ nhớ.</summary>
    public static readonly TimeSpan IdleExpiry = TimeSpan.FromHours(6);

    /// <summary>Bỏ khoảng trắng thừa; rỗng/quá ngắn/quá dài/ký tự điều khiển ⇒ <c>null</c>.</summary>
    public static string? NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var collapsed = string.Join(
            ' ',
            text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        if (
            collapsed.Length is < TextMinLength or > TextMaxLength
            || collapsed.Any(c =>
                char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format
            )
        )
        {
            return null;
        }

        return collapsed;
    }
}

/// <summary>Một câu hỏi (không có tên người hỏi). <c>FromGuest</c> để gia sư biết câu đến từ khách xem lớp.</summary>
public sealed record QnaQuestionDto(
    Guid Id,
    string Text,
    int Likes,
    bool Answered,
    bool FromGuest,
    DateTimeOffset CreatedAt
);

/// <summary>
/// Danh sách câu hỏi của buổi — sự kiện <c>QnaChanged</c>/<c>GuestQnaChanged</c>. Thứ tự: chưa trả lời trước, nhiều
/// lượt thích trước, cũ trước.
/// </summary>
public sealed record QnaDto(Guid SessionId, IReadOnlyList<QnaQuestionDto> Questions);

/// <summary>Trạng thái hỏi đáp cho một người: danh sách + các câu người đó đã thích.</summary>
public sealed record QnaStateDto(QnaDto Qna, IReadOnlyList<Guid> Liked);

public enum QnaAskStatus
{
    Asked = 0,
    TooFast = 1,
    Full = 2,
}

public enum QnaModeration
{
    Answered = 0,
    Unanswered = 1,
    Hidden = 2,
}

/// <summary>Kho hỏi đáp (singleton, trong bộ nhớ, một khoá).</summary>
public interface IClassroomQnaStore
{
    QnaAskStatus Ask(
        Guid sessionId,
        Guid authorKey,
        bool fromGuest,
        string text,
        DateTimeOffset now
    );

    /// <summary>Thích/bỏ thích; câu không tồn tại (hoặc đã ẩn) ⇒ <c>false</c>.</summary>
    bool Like(Guid sessionId, Guid questionId, Guid voterKey, bool like, DateTimeOffset now);

    bool Moderate(Guid sessionId, Guid questionId, QnaModeration action, DateTimeOffset now);

    QnaDto Snapshot(Guid sessionId, DateTimeOffset now);

    QnaStateDto State(Guid sessionId, Guid viewerKey, DateTimeOffset now);
}

/// <inheritdoc />
public sealed class ClassroomQnaStore : IClassroomQnaStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Room> _rooms = [];

    private sealed class Room
    {
        public List<Question> Questions { get; } = [];
        public Dictionary<Guid, DateTimeOffset> LastAsk { get; } = [];
        public DateTimeOffset LastActivity { get; set; }
    }

    private sealed class Question
    {
        public required Guid Id { get; init; }
        public required string Text { get; init; }
        public required bool FromGuest { get; init; }
        public required DateTimeOffset CreatedAt { get; init; }
        public HashSet<Guid> Voters { get; } = [];
        public bool Answered { get; set; }
        public bool Hidden { get; set; }
    }

    public QnaAskStatus Ask(
        Guid sessionId,
        Guid authorKey,
        bool fromGuest,
        string text,
        DateTimeOffset now
    )
    {
        lock (_gate)
        {
            var room = RoomLocked(sessionId, now);
            if (
                room.LastAsk.TryGetValue(authorKey, out var last)
                && now - last < QnaRules.AskCooldown
            )
            {
                return QnaAskStatus.TooFast;
            }

            if (room.Questions.Count >= QnaRules.MaxQuestions)
            {
                return QnaAskStatus.Full;
            }

            room.LastAsk[authorKey] = now;
            room.Questions.Add(
                new Question
                {
                    Id = Guid.CreateVersion7(now),
                    Text = text,
                    FromGuest = fromGuest,
                    CreatedAt = now,
                }
            );
            return QnaAskStatus.Asked;
        }
    }

    public bool Like(Guid sessionId, Guid questionId, Guid voterKey, bool like, DateTimeOffset now)
    {
        lock (_gate)
        {
            var question = FindLocked(sessionId, questionId, now);
            if (question is null || question.Hidden)
            {
                return false;
            }

            if (like)
            {
                question.Voters.Add(voterKey);
            }
            else
            {
                question.Voters.Remove(voterKey);
            }

            return true;
        }
    }

    public bool Moderate(Guid sessionId, Guid questionId, QnaModeration action, DateTimeOffset now)
    {
        lock (_gate)
        {
            var question = FindLocked(sessionId, questionId, now);
            if (question is null || question.Hidden)
            {
                return false;
            }

            switch (action)
            {
                case QnaModeration.Answered:
                    question.Answered = true;
                    break;
                case QnaModeration.Unanswered:
                    question.Answered = false;
                    break;
                case QnaModeration.Hidden:
                    question.Hidden = true;
                    break;
                default:
                    return false;
            }

            return true;
        }
    }

    public QnaDto Snapshot(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            return SnapshotLocked(sessionId, now);
        }
    }

    public QnaStateDto State(Guid sessionId, Guid viewerKey, DateTimeOffset now)
    {
        lock (_gate)
        {
            var liked = _rooms.TryGetValue(sessionId, out var room)
                ? room
                    .Questions.Where(q => !q.Hidden && q.Voters.Contains(viewerKey))
                    .Select(q => q.Id)
                    .ToList()
                : [];
            return new QnaStateDto(SnapshotLocked(sessionId, now), liked);
        }
    }

    private QnaDto SnapshotLocked(Guid sessionId, DateTimeOffset now)
    {
        PurgeLocked(now);
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return new QnaDto(sessionId, []);
        }

        return new QnaDto(
            sessionId,
            [
                .. room
                    .Questions.Where(q => !q.Hidden)
                    .OrderBy(q => q.Answered)
                    .ThenByDescending(q => q.Voters.Count)
                    .ThenBy(q => q.CreatedAt)
                    .Select(q => new QnaQuestionDto(
                        q.Id,
                        q.Text,
                        q.Voters.Count,
                        q.Answered,
                        q.FromGuest,
                        q.CreatedAt
                    )),
            ]
        );
    }

    private Question? FindLocked(Guid sessionId, Guid questionId, DateTimeOffset now)
    {
        PurgeLocked(now);
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return null;
        }

        room.LastActivity = now;
        return room.Questions.Find(q => q.Id == questionId);
    }

    private Room RoomLocked(Guid sessionId, DateTimeOffset now)
    {
        PurgeLocked(now);
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            room = new Room();
            _rooms[sessionId] = room;
        }

        room.LastActivity = now;
        return room;
    }

    private void PurgeLocked(DateTimeOffset now)
    {
        foreach (
            var stale in _rooms
                .Where(r => now - r.Value.LastActivity > QnaRules.IdleExpiry)
                .Select(r => r.Key)
                .ToList()
        )
        {
            _rooms.Remove(stale);
        }
    }
}

/// <summary>Người hỏi/thích đã được kiểm quyền: khoá (user id hoặc guest id), là khách, là gia sư buổi đó.</summary>
public sealed record QnaActor(Guid SessionId, Guid Key, bool IsGuest, bool IsTutor);

/// <summary>Logic chung cho học viên (hub phòng học) và khách (hub khách) — handler chỉ lo xác thực.</summary>
public sealed class ClassroomQnaService(
    IClassroomQnaStore store,
    IModerationData moderation,
    TimeProvider time
)
{
    public Result<QnaDto> Ask(QnaActor actor, string? text)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (actor.IsTutor)
        {
            return ClassroomErrors.QnaStudentsOnly;
        }

        var normalized = QnaRules.NormalizeText(text);
        if (normalized is null || moderation.Blocked.Contains(normalized))
        {
            return ClassroomErrors.QnaQuestionInvalid;
        }

        var now = time.GetUtcNow();
        return store.Ask(actor.SessionId, actor.Key, actor.IsGuest, normalized, now) switch
        {
            QnaAskStatus.Asked => store.Snapshot(actor.SessionId, now),
            QnaAskStatus.TooFast => ClassroomErrors.QnaTooFast,
            _ => ClassroomErrors.QnaFull,
        };
    }

    public Result<QnaStateDto> Like(QnaActor actor, Guid questionId, bool like)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var now = time.GetUtcNow();
        return store.Like(actor.SessionId, questionId, actor.Key, like, now)
            ? store.State(actor.SessionId, actor.Key, now)
            : ClassroomErrors.QnaQuestionNotFound;
    }

    public Result<QnaDto> Moderate(QnaActor actor, Guid questionId, string? action)
    {
        ArgumentNullException.ThrowIfNull(actor);
        if (!actor.IsTutor)
        {
            return ClassroomErrors.QnaTutorOnly;
        }

        QnaModeration? parsed = action switch
        {
            "answered" => QnaModeration.Answered,
            "unanswered" => QnaModeration.Unanswered,
            "hidden" => QnaModeration.Hidden,
            _ => null,
        };
        if (parsed is not { } valid)
        {
            return ClassroomErrors.QnaQuestionNotFound;
        }

        var now = time.GetUtcNow();
        return store.Moderate(actor.SessionId, questionId, valid, now)
            ? store.Snapshot(actor.SessionId, now)
            : ClassroomErrors.QnaQuestionNotFound;
    }

    public QnaStateDto State(QnaActor actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return store.State(actor.SessionId, actor.Key, time.GetUtcNow());
    }
}

/// <summary>Hub phòng học: kiểm thành viên phòng (đã <c>JoinSession</c>) rồi lấy vai trò gia sư/học viên.</summary>
public sealed class ClassroomQnaActorResolver(ClassroomRoomGuard guard, IWhiteboardStore rooms)
{
    public async ValueTask<Result<QnaActor>> ResolveAsync(
        Guid sessionId,
        string connectionId,
        CancellationToken cancellationToken
    )
    {
        var member = await guard.RequireAsync(
            sessionId,
            connectionId,
            ClassroomEventKind.Qna,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var userId = member.Value.UserId;
        return new QnaActor(sessionId, userId, IsGuest: false, rooms.TutorOf(sessionId) == userId);
    }
}

/// <summary>Học viên/gia sư gửi câu hỏi (gia sư ⇒ <c>classroom.qna_students_only</c>).</summary>
public sealed record AskQnaCommand(Guid SessionId, string ConnectionId, string? Text)
    : ICommand<Result<QnaDto>>;

public sealed class AskQnaCommandHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomQnaService qna
) : ICommandHandler<AskQnaCommand, Result<QnaDto>>
{
    public async ValueTask<Result<QnaDto>> Handle(
        AskQnaCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = await resolver.ResolveAsync(
            command.SessionId,
            command.ConnectionId,
            cancellationToken
        );
        return actor.IsSuccess ? qna.Ask(actor.Value, command.Text) : actor.Error;
    }
}

public sealed record LikeQnaCommand(Guid SessionId, string ConnectionId, Guid QuestionId, bool Like)
    : ICommand<Result<QnaStateDto>>;

public sealed class LikeQnaCommandHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomQnaService qna
) : ICommandHandler<LikeQnaCommand, Result<QnaStateDto>>
{
    public async ValueTask<Result<QnaStateDto>> Handle(
        LikeQnaCommand command,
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
            ? qna.Like(actor.Value, command.QuestionId, command.Like)
            : actor.Error;
    }
}

/// <summary>Gia sư: <c>answered|unanswered|hidden</c>.</summary>
public sealed record ModerateQnaCommand(
    Guid SessionId,
    string ConnectionId,
    Guid QuestionId,
    string? Action
) : ICommand<Result<QnaDto>>;

public sealed class ModerateQnaCommandHandler(
    ClassroomQnaActorResolver resolver,
    ClassroomQnaService qna
) : ICommandHandler<ModerateQnaCommand, Result<QnaDto>>
{
    public async ValueTask<Result<QnaDto>> Handle(
        ModerateQnaCommand command,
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
            ? qna.Moderate(actor.Value, command.QuestionId, command.Action)
            : actor.Error;
    }
}

public sealed record GetQnaQuery(Guid SessionId, string ConnectionId) : IQuery<Result<QnaStateDto>>;

public sealed class GetQnaQueryHandler(ClassroomQnaActorResolver resolver, ClassroomQnaService qna)
    : IQueryHandler<GetQnaQuery, Result<QnaStateDto>>
{
    public async ValueTask<Result<QnaStateDto>> Handle(
        GetQnaQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var actor = await resolver.ResolveAsync(
            query.SessionId,
            query.ConnectionId,
            cancellationToken
        );
        return actor.IsSuccess ? qna.State(actor.Value) : actor.Error;
    }
}

/// <summary>Khách (mã QR): xác thực token khách, vé máy chiếu không được gửi/thích.</summary>
public sealed class GuestQnaActorResolver(
    IGuestInviteStore guests,
    ClassroomRateLimiter limiter,
    TimeProvider time
)
{
    public Result<QnaActor> Resolve(string? token)
    {
        if (guests.Authenticate(token, time.GetUtcNow()) is not { Presenter: false } pass)
        {
            return ClassroomErrors.GuestUnauthorized;
        }

        if (!limiter.TryAcquire(pass.GuestId, pass.SessionId, ClassroomEventKind.Qna))
        {
            return ClassroomErrors.RateLimited;
        }

        return new QnaActor(pass.SessionId, pass.GuestId, IsGuest: true, IsTutor: false);
    }
}

public sealed record GuestAskQnaCommand(string? Token, string? Text) : ICommand<Result<QnaDto>>;

public sealed class GuestAskQnaCommandHandler(
    GuestQnaActorResolver resolver,
    ClassroomQnaService qna
) : ICommandHandler<GuestAskQnaCommand, Result<QnaDto>>
{
    public ValueTask<Result<QnaDto>> Handle(
        GuestAskQnaCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = resolver.Resolve(command.Token);
        return ValueTask.FromResult(
            actor.IsSuccess
                ? qna.Ask(actor.Value, command.Text)
                : Result<QnaDto>.Failure(actor.Error)
        );
    }
}

public sealed record GuestLikeQnaCommand(string? Token, Guid QuestionId, bool Like)
    : ICommand<Result<QnaStateDto>>;

public sealed class GuestLikeQnaCommandHandler(
    GuestQnaActorResolver resolver,
    ClassroomQnaService qna
) : ICommandHandler<GuestLikeQnaCommand, Result<QnaStateDto>>
{
    public ValueTask<Result<QnaStateDto>> Handle(
        GuestLikeQnaCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var actor = resolver.Resolve(command.Token);
        return ValueTask.FromResult(
            actor.IsSuccess
                ? qna.Like(actor.Value, command.QuestionId, command.Like)
                : Result<QnaStateDto>.Failure(actor.Error)
        );
    }
}
