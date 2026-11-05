using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Disputes;

/// <summary>Trạng thái khiếu nại: <see cref="Open"/> → <see cref="Released"/> (trả gia sư) / <see cref="Refunded"/> (hoàn học viên).</summary>
public enum DisputeStatus
{
    Open = 0,
    Released = 1,
    Refunded = 2,
}

/// <summary>Quyết định của admin cho khiếu nại.</summary>
public enum DisputeResolution
{
    Release = 0,
    Refund = 1,
}

/// <summary>
/// Khiếu nại của học viên cho một buổi đã hoàn thành/vắng mặt trong cửa sổ khiếu nại (P10): dừng giải ngân buổi đó
/// (<see cref="PayoutStatus.Disputed"/>) tới khi admin chốt. Mỗi buổi tối đa một khiếu nại.
/// </summary>
public sealed class SessionDispute : AuditableEntity
{
    public const int ReasonMaxLength = 2000;
    public const int NoteMaxLength = 2000;

    private SessionDispute() { }

    private SessionDispute(Guid bookingId, Guid sessionId, Guid studentId, string reason)
    {
        BookingId = bookingId;
        SessionId = sessionId;
        StudentId = studentId;
        Reason = reason;
        Status = DisputeStatus.Open;
    }

    public Guid BookingId { get; private set; }

    public Guid SessionId { get; private set; }

    public Guid StudentId { get; private set; }

    public string Reason { get; private set; } = string.Empty;

    public DisputeStatus Status { get; private set; }

    public string? ResolutionNote { get; private set; }

    public Guid? ResolvedBy { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    /// <summary>
    /// Học viên của <paramref name="booking"/> mở khiếu nại cho buổi <see cref="PayoutStatus.ReleasePending"/> trước
    /// <see cref="BookingSession.ReleaseAfter"/>; buổi chuyển <see cref="PayoutStatus.Disputed"/>.
    /// </summary>
    public static SessionDispute Open(
        Booking booking,
        Guid sessionId,
        Guid studentId,
        string? reason,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (booking.StudentId != studentId)
        {
            throw new DomainException("dispute.not_owner", DomainMessages.DisputeNotOwner);
        }

        var validReason = DomainGuard.RequiredText(
            reason,
            ReasonMaxLength,
            "dispute.reason_required",
            MessageFormat.Format(DomainMessages.DisputeReasonRequired, ReasonMaxLength)
        );
        booking.DisputeSession(sessionId, now);

        var dispute = new SessionDispute(booking.Id, sessionId, studentId, validReason);
        dispute.CreatedAt = now.ToUniversalTime();
        return dispute;
    }

    /// <summary>
    /// Admin chốt khiếu nại (ghi chú bắt buộc): <see cref="DisputeResolution.Release"/> ⇒ buổi
    /// <see cref="PayoutStatus.Released"/>, <see cref="DisputeResolution.Refund"/> ⇒ <see cref="PayoutStatus.Refunded"/>.
    /// Trả về buổi (để lấy số tiền ghi sổ).
    /// </summary>
    public BookingSession Resolve(
        Booking booking,
        DisputeResolution resolution,
        Guid adminId,
        string? note,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        if (Status != DisputeStatus.Open)
        {
            throw new DomainException(
                "dispute.already_resolved",
                DomainMessages.DisputeAlreadyResolved
            );
        }

        if (booking.Id != BookingId || !Enum.IsDefined(resolution))
        {
            throw new DomainException(
                "dispute.invalid_resolution",
                DomainMessages.DisputeInvalidResolution
            );
        }

        ResolutionNote = DomainGuard.RequiredText(
            note,
            NoteMaxLength,
            "dispute.note_required",
            MessageFormat.Format(DomainMessages.DisputeNoteRequired, NoteMaxLength)
        );
        var release = resolution == DisputeResolution.Release;
        var session = booking.ResolveSessionDispute(SessionId, release);
        ResolvedBy = adminId;
        ResolvedAt = now.ToUniversalTime();
        Status = release ? DisputeStatus.Released : DisputeStatus.Refunded;
        return session;
    }
}
