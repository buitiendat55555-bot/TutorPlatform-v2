using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Thông tin vào phòng học (<c>GET /api/classroom/sessions/{sessionId}</c>, R8–R9). Chỉ học viên/gia sư của booking (khác ⇒
/// 404 <c>classroom.session_not_found</c>); booking không <c>Confirmed</c> hoặc buổi không <c>Scheduled</c> ⇒ 400
/// <c>classroom.session_unavailable</c>; ngoài cửa sổ giờ vẫn trả thông tin với <c>canJoinNow = false</c>. Lần đầu (khi có
/// cấu hình <c>Classroom:FallbackMeetingBaseUrl</c>) sinh link phòng dự phòng ngẫu nhiên 128 bit và lưu vào
/// <c>booking_sessions.meeting_url</c> — các lần sau trả lại đúng link đó.
/// </summary>
public sealed record GetClassroomSessionQuery(Guid SessionId) : IQuery<Result<ClassroomSessionDto>>;

public sealed class GetClassroomSessionQueryHandler(
    ClassroomAccess access,
    ClassroomSettings settings,
    IBookingRepository bookings,
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser,
    TimeProvider time
) : IQueryHandler<GetClassroomSessionQuery, Result<ClassroomSessionDto>>
{
    public async ValueTask<Result<ClassroomSessionDto>> Handle(
        GetClassroomSessionQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var session = await access.FindForMemberAsync(query.SessionId, userId, cancellationToken);
        if (session is null)
        {
            return ClassroomErrors.SessionNotFound;
        }

        if (!session.IsAvailable)
        {
            return ClassroomErrors.SessionUnavailable;
        }

        var meetingUrl = session.MeetingUrl;
        // Lớp nhóm không có booking để lưu link dự phòng (Jitsi) — chỉ dùng phòng WebRTC mesh.
        if (
            meetingUrl is null
            && !session.IsGroup
            && settings.FallbackMeetingBaseUrl is { } baseUrl
        )
        {
            meetingUrl = await AssignMeetingUrlAsync(session, baseUrl, cancellationToken);
        }

        var names = await access.NamesAsync(session, cancellationToken);
        var counterpartId = session.CounterpartOf(userId);
        var now = time.GetUtcNow();
        return new ClassroomSessionDto(
            session.SessionId,
            session.BookingId,
            session.SubjectName,
            session.StartsAt,
            session.EndsAt,
            userId == session.TutorUserId ? Roles.Tutor : Roles.Student,
            new ClassroomCounterpartDto(
                counterpartId,
                names.GetValueOrDefault(counterpartId, string.Empty)
            ),
            IceServersFor(userId, now),
            meetingUrl,
            settings.JoinFrom(session.StartsAt),
            settings.JoinUntil(session.EndsAt),
            access.IsWithinWindow(session, now),
            session.IsGroup,
            session.GroupTitle,
            session.Capacity,
            [
                .. session.Members.Select(id => new ClassroomParticipantDto(
                    id,
                    names.GetValueOrDefault(id, string.Empty)
                )),
            ]
        );
    }

    /// <summary>ICE tĩnh (STUN...) + TURN với credential ngắn hạn riêng của người này (chỉ khi bật TURN).</summary>
    private IReadOnlyList<IceServerDto> IceServersFor(Guid userId, DateTimeOffset now) =>
        settings.Turn is { } turn
            ? [.. settings.IceServers, turn.CreateIceServer(userId, now)]
            : settings.IceServers;

    private async Task<string?> AssignMeetingUrlAsync(
        ClassroomSessionInfo session,
        string baseUrl,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(session.BookingId, cancellationToken);
        if (booking is null)
        {
            return null;
        }

        var url = booking.AssignMeetingUrl(session.SessionId, MeetingRoomName.NewUrl(baseUrl));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return url;
        }
        catch (ConcurrencyConflictException)
        {
            // Lần gọi song song đã gán trước: đọc lại link đã lưu (projection đi thẳng xuống CSDL).
            return await executor.FirstOrDefaultAsync(
                db.BookingSessions.Where(s => s.Id == session.SessionId).Select(s => s.MeetingUrl),
                cancellationToken
            );
        }
    }
}
