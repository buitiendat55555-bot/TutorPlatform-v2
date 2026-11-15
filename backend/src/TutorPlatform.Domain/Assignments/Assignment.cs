using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Assignments;

/// <summary>
/// Trạng thái bài tập: <see cref="Open"/> (đã giao, chưa nộp) → <see cref="Submitted"/> (học viên đã nộp, được nộp lại
/// tới hạn) → <see cref="Graded"/> (gia sư đã chốt điểm, khoá).
/// </summary>
public enum AssignmentStatus
{
    Open = 0,
    Submitted = 1,
    Graded = 2,
}

/// <summary>
/// Bài tập gia sư giao cho học viên của một lịch đặt; bài nộp nằm cùng bản ghi (một bài nộp hiện hành). AI chấm sơ bộ
/// chỉ để tham khảo, KHÔNG đổi <see cref="Status"/>; điểm cuối do gia sư chốt (thang <see cref="MaxScore"/>, bước
/// <see cref="ScoreStep"/>). Mọi bất biến nằm ở đây; kiểm tra sở hữu tài nguyên (404) do handler.
/// </summary>
public sealed class Assignment : AuditableEntity
{
    public const int TitleMaxLength = 200;
    public const int InstructionsMaxLength = 4000;
    public const int SubmissionMaxLength = 8000;
    public const int FeedbackMaxLength = 2000;

    /// <summary>Thang điểm cố định 0 đến 10.</summary>
    public const decimal MaxScore = 10m;

    public const decimal ScoreStep = 0.5m;

    /// <summary>Số bài chưa chấm xong (Open + Submitted) tối đa trên một lịch đặt.</summary>
    public const int MaxUnfinishedPerBooking = 20;

    private Assignment() { }

    private Assignment(
        Booking booking,
        Guid tutorUserId,
        string title,
        string instructions,
        DateTimeOffset dueAt,
        DateTimeOffset now
    )
    {
        BookingId = booking.Id;
        TutorProfileId = booking.TutorProfileId;
        TutorUserId = tutorUserId;
        StudentId = booking.StudentId;
        Title = title;
        Instructions = instructions;
        DueAt = dueAt;
        Status = AssignmentStatus.Open;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid BookingId { get; private set; }

    public Guid TutorProfileId { get; private set; }

    /// <summary>Id tài khoản gia sư (<c>users.id</c>) giao bài.</summary>
    public Guid TutorUserId { get; private set; }

    /// <summary>Id tài khoản học viên (<c>users.id</c>) của lịch đặt.</summary>
    public Guid StudentId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Instructions { get; private set; } = string.Empty;

    /// <summary>Hạn nộp (UTC).</summary>
    public DateTimeOffset DueAt { get; private set; }

    public AssignmentStatus Status { get; private set; }

    public string? SubmissionText { get; private set; }

    public DateTimeOffset? SubmittedAt { get; private set; }

    /// <summary>Điểm AI chấm sơ bộ (0–10, chỉ tham khảo).</summary>
    public decimal? AiScore { get; private set; }

    public string? AiFeedback { get; private set; }

    public DateTimeOffset? AiGradedAt { get; private set; }

    /// <summary>Điểm cuối do gia sư chốt (0–10, bước 0,5).</summary>
    public decimal? FinalScore { get; private set; }

    public string? TutorFeedback { get; private set; }

    public DateTimeOffset? GradedAt { get; private set; }

    /// <summary>
    /// Giao bài trên <paramref name="booking"/> (đã thanh toán/xác nhận/hoàn thành; không phải đã huỷ, từ chối, hết hạn,
    /// chưa thanh toán). Hạn nộp phải ở tương lai.
    /// </summary>
    public static Assignment Create(
        Booking booking,
        Guid tutorUserId,
        string? title,
        string? instructions,
        DateTimeOffset dueAt,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(booking);
        DomainGuard.NotEmpty(
            tutorUserId,
            "assignment.not_owner",
            DomainMessages.AssignmentNotOwner
        );
        if (
            booking.Status
            is not (BookingStatus.Pending or BookingStatus.Confirmed or BookingStatus.Completed)
        )
        {
            throw new DomainException(
                "assignment.booking_not_active",
                DomainMessages.AssignmentBookingNotActive
            );
        }

        var validTitle = DomainGuard.RequiredText(
            title,
            TitleMaxLength,
            "assignment.invalid_title",
            MessageFormat.Format(DomainMessages.AssignmentInvalidTitle, TitleMaxLength)
        );
        var validInstructions = DomainGuard.RequiredText(
            instructions,
            InstructionsMaxLength,
            "assignment.invalid_instructions",
            MessageFormat.Format(
                DomainMessages.AssignmentInvalidInstructions,
                InstructionsMaxLength
            )
        );
        if (dueAt.ToUniversalTime() <= now.ToUniversalTime())
        {
            throw new DomainException(
                "assignment.invalid_due_date",
                DomainMessages.AssignmentInvalidDueDate
            );
        }

        return new Assignment(
            booking,
            tutorUserId,
            validTitle,
            validInstructions,
            dueAt.ToUniversalTime(),
            now
        );
    }

    /// <summary>
    /// Học viên của bài nộp (lại) bài làm trước hạn khi chưa chấm xong. Nộp lại thay bài cũ và xoá điểm/nhận xét AI vì
    /// chúng chấm cho bài cũ.
    /// </summary>
    public void Submit(Guid studentId, string? text, DateTimeOffset now)
    {
        if (studentId != StudentId)
        {
            throw new DomainException("assignment.not_owner", DomainMessages.AssignmentNotOwner);
        }

        if (Status == AssignmentStatus.Graded)
        {
            throw new DomainException(
                "assignment.already_graded",
                DomainMessages.AssignmentAlreadyGraded
            );
        }

        if (now.ToUniversalTime() > DueAt)
        {
            throw new DomainException("assignment.past_due", DomainMessages.AssignmentPastDue);
        }

        SubmissionText = DomainGuard.RequiredText(
            text,
            SubmissionMaxLength,
            "assignment.invalid_submission",
            MessageFormat.Format(DomainMessages.AssignmentInvalidSubmission, SubmissionMaxLength)
        );
        SubmittedAt = now.ToUniversalTime();
        AiScore = null;
        AiFeedback = null;
        AiGradedAt = null;
        Status = AssignmentStatus.Submitted;
    }

    /// <summary>Ghi điểm AI chấm sơ bộ cho bài nộp hiện tại; chỉ khi đã nộp và chưa chốt. Không đổi trạng thái.</summary>
    public void RecordAiGrade(decimal score, string? feedback, DateTimeOffset now)
    {
        EnsureSubmitted();
        if (score is < 0m or > MaxScore)
        {
            throw new DomainException(
                "assignment.invalid_score",
                MessageFormat.Format(DomainMessages.AssignmentInvalidScore, MaxScore, ScoreStep)
            );
        }

        AiFeedback = DomainGuard.RequiredText(
            feedback,
            FeedbackMaxLength,
            "assignment.invalid_feedback",
            MessageFormat.Format(DomainMessages.AssignmentInvalidFeedback, FeedbackMaxLength)
        );
        AiScore = score;
        AiGradedAt = now.ToUniversalTime();
    }

    /// <summary>Gia sư giao bài chốt điểm cuối (0–10, bước 0,5) cho bài đã nộp; nhận xét tuỳ chọn.</summary>
    public void Grade(Guid tutorUserId, decimal score, string? feedback, DateTimeOffset now)
    {
        if (tutorUserId != TutorUserId)
        {
            throw new DomainException("assignment.not_owner", DomainMessages.AssignmentNotOwner);
        }

        EnsureSubmitted();
        if (score is < 0m or > MaxScore || score % ScoreStep != 0m)
        {
            throw new DomainException(
                "assignment.invalid_score",
                MessageFormat.Format(DomainMessages.AssignmentInvalidScore, MaxScore, ScoreStep)
            );
        }

        TutorFeedback = DomainGuard.OptionalText(
            feedback,
            FeedbackMaxLength,
            "assignment.invalid_feedback",
            MessageFormat.Format(DomainMessages.AssignmentInvalidFeedback, FeedbackMaxLength)
        );
        FinalScore = score;
        GradedAt = now.ToUniversalTime();
        Status = AssignmentStatus.Graded;
    }

    private void EnsureSubmitted()
    {
        switch (Status)
        {
            case AssignmentStatus.Open:
                throw new DomainException(
                    "assignment.not_submitted",
                    DomainMessages.AssignmentNotSubmitted
                );
            case AssignmentStatus.Graded:
                throw new DomainException(
                    "assignment.already_graded",
                    DomainMessages.AssignmentAlreadyGraded
                );
        }
    }
}
