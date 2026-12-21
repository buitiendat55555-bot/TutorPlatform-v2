using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Khách vào lớp học thử bằng mã QR (Đợt 16, ADR 0028): gia sư bấm "Mời khách" ⇒ mã 6 số + link; khách mở link trên
/// điện thoại (web), tự nhập tên, KHÔNG cần tài khoản. Khách chỉ được xem thông tin lớp, thả cảm xúc và trả lời kiểm tra
/// nhanh — không vào bảng trắng, không có video/âm thanh, không gọi được API nào khác (token khách không phải JWT).
/// Lời mời và khách nằm trong bộ nhớ (như kiểm tra nhanh): hết hạn theo thời gian, khởi động lại máy chủ là hết.
/// </summary>
public static class GuestRules
{
    /// <summary>Mã mời: 6 chữ số.</summary>
    public const int CodeLength = 6;

    public const int DefaultMinutes = 30;
    public const int MaxMinutes = 120;
    public const int DefaultMaxGuests = 10;
    public const int MaxGuestsLimit = 30;
    public const int NameMaxLength = 40;

    /// <summary>Số vé máy chiếu giữ cùng lúc cho một lời mời (mở lại trang thì vé cũ nhất bị thay).</summary>
    public const int MaxPresenters = 3;

    /// <summary>
    /// Đợt 19: khoá máy chiếu — 8 ký tự ngẫu nhiên từ <see cref="PresenterKeyAlphabet"/> (~40 bit; cổng đổi vé đã giới
    /// hạn tần suất theo IP nên không dò được). Mã 6 số in trên QR là công khai nên không đủ để xin vé máy chiếu; khoá
    /// chỉ có trong lời mời trả cho gia sư (link màn trình chiếu, sau dấu <c>#</c>). Ngắn để gõ tay được trên laptop.
    /// </summary>
    public const int PresenterKeyLength = 8;

    /// <summary>Chữ hoa + số, bỏ ký tự dễ nhầm (0/O, 1/I/L) khi đọc từ điện thoại rồi gõ lại.</summary>
    public const string PresenterKeyAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    /// <summary>Khoá máy chiếu chuẩn hoá (chữ hoa); sai độ dài/ký tự ⇒ <c>null</c>.</summary>
    public static string? NormalizePresenterKey(string? key)
    {
        var upper = key?.Trim().ToUpperInvariant();
        return upper is { Length: PresenterKeyLength } && upper.All(PresenterKeyAlphabet.Contains)
            ? upper
            : null;
    }

    /// <summary>Đường dẫn màn trình chiếu: khoá nằm sau <c>#</c> nên không đi vào log máy chủ/proxy.</summary>
    public static string PresentPath(string code, string presenterKey) =>
        $"/trinh-chieu/{code}#k={presenterKey}";

    /// <summary>Hậu tố tên khách trên bảng xếp hạng (phân biệt với học viên thật).</summary>
    public const string GuestSuffix = " (khách)";

    /// <summary>Cảm xúc khách được thả (không giơ tay — khách không nói được).</summary>
    public static IReadOnlySet<string> Reactions { get; } =
        new HashSet<string>(
            [ClassroomReactionKinds.Understood, ClassroomReactionKinds.SlowDown],
            StringComparer.Ordinal
        );

    /// <summary>Đường dẫn trang khách trên web (link trong QR = <c>App:WebBaseUrl</c> + đường dẫn này).</summary>
    public static string JoinPath(string code) => $"/khach/{code}";

    /// <summary>Tên hiển thị: bỏ khoảng trắng thừa; rỗng/ký tự điều khiển ⇒ không hợp lệ.</summary>
    public static string? NormalizeName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var collapsed = string.Join(
            ' ',
            name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
        );
        if (
            collapsed.Length > NameMaxLength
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

/// <summary>Lời mời khách; <c>JoinUrl</c> (link trong QR) do endpoint ghép từ <c>App:WebBaseUrl</c> + <c>JoinPath</c>.</summary>
public sealed record GuestInviteDto(
    Guid SessionId,
    string Code,
    string JoinPath,
    DateTimeOffset ExpiresAt,
    int MaxGuests,
    IReadOnlyList<string> Guests,
    string? JoinUrl = null,
    string? PresentPath = null,
    string? PresentUrl = null
);

public sealed record GuestJoinedDto(
    string Token,
    Guid GuestId,
    string Name,
    Guid SessionId,
    string Title,
    string SubjectName,
    string TutorName,
    DateTimeOffset ExpiresAt
);

/// <summary>Trạng thái phòng cho khách khi nối hub: thông tin lớp + kiểm tra nhanh gần nhất (nếu có).</summary>
public sealed record GuestRoomDto(
    Guid GuestId,
    string Name,
    Guid SessionId,
    string Title,
    string SubjectName,
    string TutorName,
    DateTimeOffset ExpiresAt,
    LiveQuizDto? LiveQuiz,
    QnaStateDto? Qna = null,
    bool Presenter = false,
    PollStateDto? Poll = null
);

/// <summary>Sự kiện <c>GuestReactionReceived</c> tới phòng học (gia sư/học viên thấy khách thả cảm xúc).</summary>
public sealed record GuestReactionDto(
    Guid SessionId,
    Guid GuestId,
    string Name,
    string Kind,
    DateTimeOffset At
);

/// <summary>Sự kiện <c>GuestSessionEnded</c> tới khách khi gia sư thu hồi lời mời.</summary>
public sealed record GuestSessionEndedDto(Guid SessionId);

/// <summary>Một khách đã vào (khoá theo băm SHA-256 của token, không giữ token gốc).</summary>
public sealed record GuestPass(
    Guid GuestId,
    string Name,
    Guid SessionId,
    string Title,
    string SubjectName,
    string TutorName,
    DateTimeOffset ExpiresAt,
    bool Presenter = false
);

/// <summary>Vé máy chiếu (Đợt 17): xem như khách nhưng không tính vào số khách, không gửi gì, không lên bảng xếp hạng.</summary>
public sealed record GuestPresenterDto(
    string Token,
    Guid SessionId,
    string Code,
    string Title,
    string SubjectName,
    string TutorName,
    DateTimeOffset ExpiresAt
);

public enum GuestJoinStatus
{
    Joined = 0,
    NotFound = 1,
    Full = 2,
}

public sealed record GuestJoinOutcome(
    GuestJoinStatus Status,
    string? Token = null,
    GuestPass? Pass = null
);

/// <summary>Lời mời + khách (singleton, trong bộ nhớ, mọi truy cập qua một khoá).</summary>
public interface IGuestInviteStore
{
    /// <summary>Tạo (hoặc thay) lời mời của buổi: mã mới, khách cũ bị mời ra.</summary>
    GuestInviteDto Create(
        Guid sessionId,
        string title,
        string subjectName,
        string tutorName,
        DateTimeOffset expiresAt,
        int maxGuests,
        DateTimeOffset now
    );

    GuestInviteDto? Get(Guid sessionId, DateTimeOffset now);

    /// <summary>Thu hồi; trả <c>true</c> nếu có lời mời còn hạn.</summary>
    bool Revoke(Guid sessionId, DateTimeOffset now);

    GuestJoinOutcome Join(string code, string name, DateTimeOffset now);

    /// <summary>
    /// Vé máy chiếu (Đợt 17; tối đa <see cref="GuestRules.MaxPresenters"/>, cũ nhất bị thay). Đợt 19: phải kèm khoá máy
    /// chiếu của lời mời (chỉ gia sư có) — mã sai hoặc khoá sai ⇒ <c>null</c>, nên người chỉ biết mã QR không đẩy được
    /// vé của máy chiếu thật ra.
    /// </summary>
    GuestPresenterDto? Present(string code, string presenterKey, DateTimeOffset now);

    /// <summary>Khách của token (còn hạn, lời mời chưa thu hồi); sai ⇒ <c>null</c>.</summary>
    GuestPass? Authenticate(string? token, DateTimeOffset now);

    /// <summary>Khách còn hạn của buổi (để thêm vào kiểm tra nhanh vừa bắt đầu).</summary>
    IReadOnlyList<GuestPass> GuestsOf(Guid sessionId, DateTimeOffset now);

    /// <summary>Đợt 17: nạp lại lời mời đã lưu (lúc API khởi động); hết hạn thì bỏ qua.</summary>
    void Restore(GuestInviteSnapshot invite, DateTimeOffset now);

    /// <summary>
    /// Đợt 18: nhóm SignalR của lời mời CÒN HIỆU LỰC của buổi (<see cref="RealtimeGroups.ClassroomGuests"/>); không có
    /// (chưa mời, hết hạn, đã thu hồi) ⇒ <c>null</c> và không gửi gì tới khách — khách cũ không nhận sự kiện lớp nữa.
    /// </summary>
    string? GuestGroup(Guid sessionId, DateTimeOffset now);
}

/// <summary>Lời mời đã lưu + khách (băm token) để nạp lại vào <see cref="IGuestInviteStore"/>.</summary>
public sealed record GuestInviteSnapshot(
    Guid SessionId,
    string Code,
    string Title,
    string SubjectName,
    string TutorName,
    DateTimeOffset ExpiresAt,
    int MaxGuests,
    IReadOnlyList<GuestSnapshot> Guests
);

public sealed record GuestSnapshot(Guid GuestId, string Name, string TokenHash);

/// <summary>
/// Lưu bền lời mời khách (Đợt 17, bảng <c>guest_invites</c>): ghi khi tạo/thu hồi/khách vào; kho trong bộ nhớ vẫn là
/// nơi đọc (hub, xác thực token) và được nạp lại từ đây lúc khởi động.
/// </summary>
public interface IGuestInviteRepository
{
    /// <summary>Lưu lời mời mới của buổi; lời mời cũ còn hiệu lực của buổi đó bị thu hồi.</summary>
    Task SaveAsync(
        GuestInviteSnapshot invite,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );

    Task RevokeAsync(Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken);

    Task AddGuestAsync(
        Guid sessionId,
        GuestSnapshot guest,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );

    Task<IReadOnlyList<GuestInviteSnapshot>> LoadActiveAsync(
        DateTimeOffset now,
        CancellationToken cancellationToken
    );
}

/// <inheritdoc />
public sealed class GuestInviteStore : IGuestInviteStore
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Invite> _bySession = [];
    private readonly Dictionary<string, Invite> _byCode = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GuestPass> _byTokenHash = new(StringComparer.Ordinal);

    private sealed class Invite
    {
        public required Guid SessionId { get; init; }
        public required string Code { get; init; }
        public required string Title { get; init; }
        public required string SubjectName { get; init; }
        public required string TutorName { get; init; }
        public required DateTimeOffset ExpiresAt { get; init; }
        public required int MaxGuests { get; init; }
        public List<(string TokenHash, GuestPass Pass)> Guests { get; } = [];
        public List<string> Presenters { get; } = [];

        /// <summary>Đợt 19: khoá máy chiếu (chỉ trong bộ nhớ; API khởi động lại ⇒ khoá mới, gia sư mở lại thẻ mời).</summary>
        public string PresenterKey { get; } =
            RandomNumberGenerator.GetString(
                GuestRules.PresenterKeyAlphabet,
                GuestRules.PresenterKeyLength
            );
    }

    public GuestInviteDto Create(
        Guid sessionId,
        string title,
        string subjectName,
        string tutorName,
        DateTimeOffset expiresAt,
        int maxGuests,
        DateTimeOffset now
    )
    {
        lock (_gate)
        {
            PurgeLocked(now);
            RemoveLocked(sessionId);
            string code;
            do
            {
                code = RandomNumberGenerator
                    .GetInt32(0, 1_000_000)
                    .ToString("D6", CultureInfo.InvariantCulture);
            } while (_byCode.ContainsKey(code));

            var invite = new Invite
            {
                SessionId = sessionId,
                Code = code,
                Title = title,
                SubjectName = subjectName,
                TutorName = tutorName,
                ExpiresAt = expiresAt,
                MaxGuests = maxGuests,
            };
            _bySession[sessionId] = invite;
            _byCode[code] = invite;
            return ToDto(invite);
        }
    }

    public GuestInviteDto? Get(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            return _bySession.TryGetValue(sessionId, out var invite) ? ToDto(invite) : null;
        }
    }

    public bool Revoke(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            return RemoveLocked(sessionId);
        }
    }

    public GuestJoinOutcome Join(string code, string name, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            if (!_byCode.TryGetValue(code, out var invite))
            {
                return new(GuestJoinStatus.NotFound);
            }

            if (invite.Guests.Count >= invite.MaxGuests)
            {
                return new(GuestJoinStatus.Full);
            }

            var token = Base64Url(RandomNumberGenerator.GetBytes(32));
            var pass = new GuestPass(
                Guid.NewGuid(),
                name,
                invite.SessionId,
                invite.Title,
                invite.SubjectName,
                invite.TutorName,
                invite.ExpiresAt
            );
            var hash = Hash(token);
            invite.Guests.Add((hash, pass));
            _byTokenHash[hash] = pass;
            return new(GuestJoinStatus.Joined, token, pass);
        }
    }

    public GuestPresenterDto? Present(string code, string presenterKey, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            if (
                !_byCode.TryGetValue(code, out var invite)
                || !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(
                        Hash(GuestRules.NormalizePresenterKey(presenterKey) ?? string.Empty)
                    ),
                    Encoding.UTF8.GetBytes(Hash(invite.PresenterKey))
                )
            )
            {
                return null;
            }

            if (invite.Presenters.Count >= GuestRules.MaxPresenters)
            {
                _byTokenHash.Remove(invite.Presenters[0]);
                invite.Presenters.RemoveAt(0);
            }

            var token = NewSecret();
            var hash = Hash(token);
            invite.Presenters.Add(hash);
            _byTokenHash[hash] = new GuestPass(
                Guid.NewGuid(),
                "Máy chiếu",
                invite.SessionId,
                invite.Title,
                invite.SubjectName,
                invite.TutorName,
                invite.ExpiresAt,
                Presenter: true
            );
            return new GuestPresenterDto(
                token,
                invite.SessionId,
                invite.Code,
                invite.Title,
                invite.SubjectName,
                invite.TutorName,
                invite.ExpiresAt
            );
        }
    }

    public GuestPass? Authenticate(string? token, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 128)
        {
            return null;
        }

        lock (_gate)
        {
            PurgeLocked(now);
            return _byTokenHash.TryGetValue(Hash(token), out var pass) ? pass : null;
        }
    }

    public IReadOnlyList<GuestPass> GuestsOf(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            return _bySession.TryGetValue(sessionId, out var invite)
                ? [.. invite.Guests.Select(g => g.Pass)]
                : [];
        }
    }

    public void Restore(GuestInviteSnapshot invite, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(invite);
        lock (_gate)
        {
            PurgeLocked(now);
            if (invite.ExpiresAt <= now || _byCode.ContainsKey(invite.Code))
            {
                return;
            }

            RemoveLocked(invite.SessionId);
            var restored = new Invite
            {
                SessionId = invite.SessionId,
                Code = invite.Code,
                Title = invite.Title,
                SubjectName = invite.SubjectName,
                TutorName = invite.TutorName,
                ExpiresAt = invite.ExpiresAt,
                MaxGuests = invite.MaxGuests,
            };
            foreach (var g in invite.Guests)
            {
                var pass = new GuestPass(
                    g.GuestId,
                    g.Name,
                    restored.SessionId,
                    restored.Title,
                    restored.SubjectName,
                    restored.TutorName,
                    restored.ExpiresAt
                );
                restored.Guests.Add((g.TokenHash, pass));
                _byTokenHash[g.TokenHash] = pass;
            }

            _bySession[restored.SessionId] = restored;
            _byCode[restored.Code] = restored;
        }
    }

    public string? GuestGroup(Guid sessionId, DateTimeOffset now)
    {
        lock (_gate)
        {
            PurgeLocked(now);
            return _bySession.TryGetValue(sessionId, out var invite)
                ? RealtimeGroups.ClassroomGuests(sessionId, invite.Code)
                : null;
        }
    }

    private static GuestInviteDto ToDto(Invite invite) =>
        new(
            invite.SessionId,
            invite.Code,
            GuestRules.JoinPath(invite.Code),
            invite.ExpiresAt,
            invite.MaxGuests,
            [.. invite.Guests.Select(g => g.Pass.Name)],
            PresentPath: GuestRules.PresentPath(invite.Code, invite.PresenterKey)
        );

    private bool RemoveLocked(Guid sessionId)
    {
        if (!_bySession.Remove(sessionId, out var invite))
        {
            return false;
        }

        _byCode.Remove(invite.Code);
        foreach (var (hash, _) in invite.Guests)
        {
            _byTokenHash.Remove(hash);
        }

        foreach (var hash in invite.Presenters)
        {
            _byTokenHash.Remove(hash);
        }

        return true;
    }

    private void PurgeLocked(DateTimeOffset now)
    {
        foreach (var expired in _bySession.Values.Where(i => i.ExpiresAt <= now).ToList())
        {
            RemoveLocked(expired.SessionId);
        }
    }

    /// <summary>Băm SHA-256 (hex hoa) của token khách — dạng lưu trong DB.</summary>
    public static string HashToken(string token) => Hash(token);

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string NewSecret() => Base64Url(RandomNumberGenerator.GetBytes(32));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>
/// <c>POST /api/classroom/sessions/{id}/guest-invite</c>: chỉ GIA SƯ của buổi, trong cửa sổ vào lớp. Hạn = min(số phút yêu
/// cầu, giờ đóng phòng). Tạo lại ⇒ mã mới, khách cũ bị mời ra.
/// </summary>
public sealed record CreateGuestInviteCommand(Guid SessionId, int? Minutes, int? MaxGuests)
    : ICommand<Result<GuestInviteDto>>;

public sealed class CreateGuestInviteCommandValidator : AbstractValidator<CreateGuestInviteCommand>
{
    public CreateGuestInviteCommandValidator()
    {
        RuleFor(x => x.Minutes)
            .InclusiveBetween(1, GuestRules.MaxMinutes)
            .When(x => x.Minutes is not null);
        RuleFor(x => x.MaxGuests)
            .InclusiveBetween(1, GuestRules.MaxGuestsLimit)
            .When(x => x.MaxGuests is not null);
    }
}

/// <summary>Kiểm "gia sư của buổi, phòng đang mở" dùng chung cho tạo/xem/thu hồi lời mời.</summary>
public sealed class GuestInviteGuard(
    ClassroomAccess access,
    ClassroomSettings settings,
    ICurrentUser currentUser,
    TimeProvider time
)
{
    public async Task<Result<(ClassroomSessionInfo Session, Guid TutorId)>> RequireTutorAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var session = await access.FindForMemberAsync(sessionId, userId, cancellationToken);
        if (session is null)
        {
            return ClassroomErrors.SessionNotFound;
        }

        if (session.TutorUserId != userId)
        {
            return ClassroomErrors.GuestTutorOnly;
        }

        if (!session.IsAvailable)
        {
            return ClassroomErrors.SessionUnavailable;
        }

        var now = time.GetUtcNow();
        if (!access.IsWithinWindow(session, now))
        {
            return ClassroomErrors.OutsideWindow;
        }

        return (session, userId);
    }

    public DateTimeOffset ClosesAt(ClassroomSessionInfo session) =>
        settings.JoinUntil(session.EndsAt);
}

public sealed class CreateGuestInviteCommandHandler(
    GuestInviteGuard guard,
    ClassroomAccess access,
    IGuestInviteStore store,
    IGuestInviteRepository repository,
    TimeProvider time
) : ICommandHandler<CreateGuestInviteCommand, Result<GuestInviteDto>>
{
    public async ValueTask<Result<GuestInviteDto>> Handle(
        CreateGuestInviteCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var checkedTutor = await guard.RequireTutorAsync(command.SessionId, cancellationToken);
        if (!checkedTutor.IsSuccess)
        {
            return checkedTutor.Error;
        }

        var (session, tutorId) = checkedTutor.Value;
        var now = time.GetUtcNow();
        var wanted = now.AddMinutes(command.Minutes ?? GuestRules.DefaultMinutes);
        var closes = guard.ClosesAt(session);
        var names = await access.NamesAsync(session, cancellationToken);
        var title = session.GroupTitle ?? session.SubjectName;
        var tutorName = names.TryGetValue(tutorId, out var n) ? n : string.Empty;
        var dto = store.Create(
            session.SessionId,
            title,
            session.SubjectName,
            tutorName,
            wanted < closes ? wanted : closes,
            command.MaxGuests ?? GuestRules.DefaultMaxGuests,
            now
        );
        // Đợt 17: lưu bền để API khởi động lại không mất lời mời.
        await repository.SaveAsync(
            new GuestInviteSnapshot(
                dto.SessionId,
                dto.Code,
                title,
                session.SubjectName,
                tutorName,
                dto.ExpiresAt,
                dto.MaxGuests,
                []
            ),
            now,
            cancellationToken
        );
        return dto;
    }
}

/// <summary><c>GET .../guest-invite</c>: lời mời còn hạn của buổi (gia sư); không có ⇒ <c>null</c>.</summary>
public sealed record GetGuestInviteQuery(Guid SessionId) : IQuery<Result<GuestInviteDto?>>;

public sealed class GetGuestInviteQueryHandler(
    GuestInviteGuard guard,
    IGuestInviteStore store,
    TimeProvider time
) : IQueryHandler<GetGuestInviteQuery, Result<GuestInviteDto?>>
{
    public async ValueTask<Result<GuestInviteDto?>> Handle(
        GetGuestInviteQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var checkedTutor = await guard.RequireTutorAsync(query.SessionId, cancellationToken);
        if (!checkedTutor.IsSuccess)
        {
            return checkedTutor.Error;
        }

        return store.Get(query.SessionId, time.GetUtcNow());
    }
}

/// <summary><c>DELETE .../guest-invite</c>: thu hồi — mã hết dùng được, khách đang xem bị mời ra.</summary>
public sealed record RevokeGuestInviteCommand(Guid SessionId) : ICommand<Result<bool>>;

public sealed class RevokeGuestInviteCommandHandler(
    GuestInviteGuard guard,
    IGuestInviteStore store,
    IGuestInviteRepository repository,
    TimeProvider time
) : ICommandHandler<RevokeGuestInviteCommand, Result<bool>>
{
    public async ValueTask<Result<bool>> Handle(
        RevokeGuestInviteCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var checkedTutor = await guard.RequireTutorAsync(command.SessionId, cancellationToken);
        if (!checkedTutor.IsSuccess)
        {
            return checkedTutor.Error;
        }

        var now = time.GetUtcNow();
        var revoked = store.Revoke(command.SessionId, now);
        await repository.RevokeAsync(command.SessionId, now, cancellationToken);
        return revoked;
    }
}

/// <summary>
/// <c>POST /api/classroom/guest/join</c> (không cần đăng nhập, giới hạn tần suất theo IP): mã sai/hết hạn ⇒ 404 (không
/// phân biệt để không lộ mã nào tồn tại), đủ khách ⇒ 409. Trả token khách (ngẫu nhiên 256 bit) dùng cho hub khách.
/// </summary>
public sealed record JoinAsGuestCommand(string? Code, string? Name)
    : ICommand<Result<GuestJoinedDto>>;

public sealed class JoinAsGuestCommandValidator : AbstractValidator<JoinAsGuestCommand>
{
    public JoinAsGuestCommandValidator()
    {
        RuleFor(x => x.Code)
            .Must(c =>
                c is { Length: GuestRules.CodeLength } && c.All(ch => ch is >= '0' and <= '9')
            )
            .WithMessage(Messages.ClassroomGuestCodeInvalid);
        RuleFor(x => x.Name)
            .Must(n => GuestRules.NormalizeName(n) is not null)
            .WithMessage(Messages.ClassroomGuestNameInvalid);
    }
}

public sealed class JoinAsGuestCommandHandler(
    IGuestInviteStore store,
    IGuestInviteRepository repository,
    ILiveQuizStore quizzes,
    TimeProvider time
) : ICommandHandler<JoinAsGuestCommand, Result<GuestJoinedDto>>
{
    public async ValueTask<Result<GuestJoinedDto>> Handle(
        JoinAsGuestCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var name = GuestRules.NormalizeName(command.Name)!;
        var now = time.GetUtcNow();
        var outcome = store.Join(command.Code!, name, now);
        if (outcome.Status == GuestJoinStatus.Joined)
        {
            var pass = outcome.Pass!;
            await repository.AddGuestAsync(
                pass.SessionId,
                new GuestSnapshot(
                    pass.GuestId,
                    pass.Name,
                    GuestInviteStore.HashToken(outcome.Token!)
                ),
                now,
                cancellationToken
            );
        }

        return outcome.Status switch
        {
            GuestJoinStatus.Joined => Joined(outcome, now),
            GuestJoinStatus.Full => ClassroomErrors.GuestInviteFull,
            _ => ClassroomErrors.GuestInviteNotFound,
        };
    }

    private GuestJoinedDto Joined(GuestJoinOutcome outcome, DateTimeOffset now)
    {
        var pass = outcome.Pass!;
        // Kiểm tra nhanh đang chạy ⇒ khách có tên trên bảng xếp hạng và trả lời được ngay.
        quizzes
            .Get(pass.SessionId, now)
            ?.AddGuest(pass.GuestId, pass.Name + GuestRules.GuestSuffix);
        return new GuestJoinedDto(
            outcome.Token!,
            pass.GuestId,
            pass.Name,
            pass.SessionId,
            pass.Title,
            pass.SubjectName,
            pass.TutorName,
            pass.ExpiresAt
        );
    }
}

/// <summary>Hub khách <c>Join</c>: thông tin lớp + kiểm tra nhanh (đáp án chỉ lộ ở câu đã đóng).</summary>
public sealed record GetGuestRoomQuery(string? Token) : IQuery<Result<GuestRoomDto>>;

public sealed class GetGuestRoomQueryHandler(
    IGuestInviteStore store,
    ILiveQuizStore quizzes,
    IClassroomQnaStore qna,
    IClassroomPollStore polls,
    TimeProvider time
) : IQueryHandler<GetGuestRoomQuery, Result<GuestRoomDto>>
{
    public ValueTask<Result<GuestRoomDto>> Handle(
        GetGuestRoomQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var now = time.GetUtcNow();
        if (store.Authenticate(query.Token, now) is not { } pass)
        {
            return ValueTask.FromResult<Result<GuestRoomDto>>(ClassroomErrors.GuestUnauthorized);
        }

        var run = quizzes.Get(pass.SessionId, now);
        if (!pass.Presenter)
        {
            run?.AddGuest(pass.GuestId, pass.Name + GuestRules.GuestSuffix);
        }

        return ValueTask.FromResult<Result<GuestRoomDto>>(
            new GuestRoomDto(
                pass.GuestId,
                pass.Name,
                pass.SessionId,
                pass.Title,
                pass.SubjectName,
                pass.TutorName,
                pass.ExpiresAt,
                run?.Snapshot(pass.GuestId, viewerIsTutor: false, now) is { } live
                    ? GuestLeaderboard.ForGuests(live)
                    : null,
                qna.State(pass.SessionId, pass.GuestId, now),
                pass.Presenter,
                polls.State(pass.SessionId, pass.GuestId, now)
            )
        );
    }
}

/// <summary>Hub khách <c>SendReaction</c>: chỉ <c>understood|slow_down</c>, giới hạn tần suất như học viên.</summary>
public sealed record GuestReactionCommand(string? Token, string? Kind)
    : ICommand<Result<GuestReactionDto>>;

public sealed class GuestReactionCommandHandler(
    IGuestInviteStore store,
    ClassroomRateLimiter limiter,
    TimeProvider time
) : ICommandHandler<GuestReactionCommand, Result<GuestReactionDto>>
{
    public ValueTask<Result<GuestReactionDto>> Handle(
        GuestReactionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = time.GetUtcNow();
        Result<GuestReactionDto> result;
        if (store.Authenticate(command.Token, now) is not { Presenter: false } pass)
        {
            result = ClassroomErrors.GuestUnauthorized;
        }
        else if (command.Kind is null || !GuestRules.Reactions.Contains(command.Kind))
        {
            result = ClassroomErrors.GuestReactionNotAllowed;
        }
        else if (!limiter.TryAcquire(pass.GuestId, pass.SessionId, ClassroomEventKind.Reaction))
        {
            result = ClassroomErrors.RateLimited;
        }
        else
        {
            result = new GuestReactionDto(
                pass.SessionId,
                pass.GuestId,
                pass.Name,
                command.Kind,
                now
            );
        }

        return ValueTask.FromResult(result);
    }
}

/// <summary>Hub khách <c>AnswerLiveQuiz</c>: cùng luật điểm theo tốc độ như học viên; id khách lấy từ token.</summary>
public sealed record GuestAnswerLiveQuizCommand(
    string? Token,
    Guid QuizId,
    int QuestionIndex,
    int Choice
) : ICommand<Result<LiveQuizAnswerOutcome>>;

public sealed class GuestAnswerLiveQuizCommandHandler(
    IGuestInviteStore store,
    ILiveQuizStore quizzes,
    ClassroomRateLimiter limiter,
    TimeProvider time
) : ICommandHandler<GuestAnswerLiveQuizCommand, Result<LiveQuizAnswerOutcome>>
{
    public ValueTask<Result<LiveQuizAnswerOutcome>> Handle(
        GuestAnswerLiveQuizCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        return ValueTask.FromResult(Answer(command));
    }

    private Result<LiveQuizAnswerOutcome> Answer(GuestAnswerLiveQuizCommand command)
    {
        var now = time.GetUtcNow();
        if (store.Authenticate(command.Token, now) is not { Presenter: false } pass)
        {
            return ClassroomErrors.GuestUnauthorized;
        }

        if (!limiter.TryAcquire(pass.GuestId, pass.SessionId, ClassroomEventKind.LiveQuiz))
        {
            return ClassroomErrors.RateLimited;
        }

        var run = quizzes.Get(pass.SessionId, now);
        if (run is null || run.QuizId != command.QuizId)
        {
            return ClassroomErrors.LiveQuizNotFound;
        }

        run.AddGuest(pass.GuestId, pass.Name + GuestRules.GuestSuffix);
        var outcome = run.Answer(pass.GuestId, command.QuestionIndex, command.Choice, now);
        return outcome.Status switch
        {
            LiveQuizAnswerStatus.Accepted => outcome,
            LiveQuizAnswerStatus.AlreadyAnswered => ClassroomErrors.LiveQuizAlreadyAnswered,
            LiveQuizAnswerStatus.InvalidChoice => ClassroomErrors.LiveQuizInvalidChoice,
            LiveQuizAnswerStatus.NotOpen => ClassroomErrors.LiveQuizNotOpen,
            _ => ClassroomErrors.LiveQuizNotFound,
        };
    }
}

/// <summary>
/// <c>POST /api/classroom/guest/present</c> (không cần đăng nhập, giới hạn tần suất như join): trang trình chiếu
/// <c>/trinh-chieu/{mã}#k={khoá}</c> đổi mã + khoá máy chiếu lấy vé để nối hub khách ở chế độ chỉ xem. Mã sai/hết hạn hoặc
/// khoá sai ⇒ 404. Đợt 19: khoá chỉ có trong lời mời của gia sư (trước đây chỉ cần mã QR công khai — ai có mã cũng xin
/// được vé, quá 3 vé thì vé của máy chiếu thật bị thay).
/// </summary>
public sealed record PresentGuestInviteCommand(string? Code, string? Key = null)
    : ICommand<Result<GuestPresenterDto>>;

public sealed class PresentGuestInviteCommandValidator
    : AbstractValidator<PresentGuestInviteCommand>
{
    public PresentGuestInviteCommandValidator()
    {
        RuleFor(x => x.Code)
            .Must(c =>
                c is { Length: GuestRules.CodeLength } && c.All(ch => ch is >= '0' and <= '9')
            )
            .WithMessage(Messages.ClassroomGuestCodeInvalid);
        // Đợt 19: khoá máy chiếu (link từ thẻ mời của gia sư). Thiếu/sai dạng ⇒ 400; sai khoá ⇒ 404 như mã sai.
        RuleFor(x => x.Key)
            .Must(k => GuestRules.NormalizePresenterKey(k) is not null)
            .WithMessage(Messages.ClassroomGuestPresenterKeyInvalid);
    }
}

public sealed class PresentGuestInviteCommandHandler(IGuestInviteStore store, TimeProvider time)
    : ICommandHandler<PresentGuestInviteCommand, Result<GuestPresenterDto>>
{
    public ValueTask<Result<GuestPresenterDto>> Handle(
        PresentGuestInviteCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        Result<GuestPresenterDto> result = store.Present(
            command.Code!,
            command.Key!,
            time.GetUtcNow()
        )
            is { } dto
            ? dto
            : ClassroomErrors.GuestInviteNotFound;
        return ValueTask.FromResult(result);
    }
}
