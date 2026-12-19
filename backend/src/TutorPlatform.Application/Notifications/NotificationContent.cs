using System.Globalization;
using System.Text;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>
/// Dựng tiêu đề/nội dung tiếng Việt của thông báo từ resx theo loại (R5): giờ hiển thị theo múi giờ cấu hình
/// (Asia/Ho_Chi_Minh, dạng <c>HH:mm dd/MM/yyyy</c>), tiền dạng <c>300.000 đ</c> — không phụ thuộc culture máy chủ. Nội
/// dung cắt theo giới hạn cột.
/// </summary>
public static class NotificationContent
{
    /// <summary>Độ dài tối đa đoạn xem trước tin nhắn.</summary>
    public const int PreviewMaxLength = 140;

    public static (string Title, string Body) Build(
        NotificationType type,
        NotificationArgs args,
        TimeZoneInfo timeZone
    )
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(timeZone);

        var actor = Text(args.ActorName, Messages.NotificationSomeone);
        var subject = Text(args.SubjectName, Messages.NotificationSomeSubject);
        var time = args.StartsAt is { } startsAt ? Time(startsAt, timeZone) : string.Empty;
        var amount = Money(args.Amount ?? 0m);

        var (title, body) = type switch
        {
            NotificationType.BookingPaid => (
                Messages.NotificationBookingPaidTitle,
                F(Messages.NotificationBookingPaidBody, actor, subject, time)
            ),
            NotificationType.BookingConfirmed => (
                Messages.NotificationBookingConfirmedTitle,
                F(Messages.NotificationBookingConfirmedBody, actor, subject, time)
            ),
            NotificationType.BookingRejected => (
                Messages.NotificationBookingRejectedTitle,
                F(Messages.NotificationBookingRejectedBody, actor, subject, time)
            ),
            NotificationType.BookingCancelled => (
                Messages.NotificationBookingCancelledTitle,
                F(Messages.NotificationBookingCancelledBody, actor, subject, time)
            ),
            NotificationType.BookingExpired => (
                Messages.NotificationBookingExpiredTitle,
                F(Messages.NotificationBookingExpiredBody, subject, actor, time)
            ),
            NotificationType.SessionReminder => (
                Messages.NotificationSessionReminderTitle,
                F(Messages.NotificationSessionReminderBody, subject, actor, time)
            ),
            NotificationType.SessionAutoCompleted => (
                Messages.NotificationSessionAutoCompletedTitle,
                F(Messages.NotificationSessionAutoCompletedBody, subject, actor, time)
            ),
            NotificationType.PayoutReleased => (
                Messages.NotificationPayoutReleasedTitle,
                F(Messages.NotificationPayoutReleasedBody, amount, subject, time)
            ),
            NotificationType.DisputeOpened => (
                Messages.NotificationDisputeOpenedTitle,
                F(Messages.NotificationDisputeOpenedBody, actor, subject, time)
            ),
            NotificationType.DisputeResolved => (
                Messages.NotificationDisputeResolvedTitle,
                args.Resolution == DisputeResolution.Refund
                    ? F(Messages.NotificationDisputeResolvedRefundBody, subject, time, amount)
                    : F(Messages.NotificationDisputeResolvedReleaseBody, subject, time)
            ),
            NotificationType.WithdrawalPaid => (
                Messages.NotificationWithdrawalPaidTitle,
                F(Messages.NotificationWithdrawalPaidBody, amount)
            ),
            NotificationType.WithdrawalRejected => (
                Messages.NotificationWithdrawalRejectedTitle,
                F(Messages.NotificationWithdrawalRejectedBody, amount)
            ),
            NotificationType.TutorProfileApproved => (
                Messages.NotificationTutorProfileApprovedTitle,
                Messages.NotificationTutorProfileApprovedBody
            ),
            NotificationType.TutorProfileRejected => (
                Messages.NotificationTutorProfileRejectedTitle,
                Messages.NotificationTutorProfileRejectedBody
            ),
            NotificationType.NewMessage => (
                F(Messages.NotificationNewMessageTitle, actor),
                args.Count is > 1
                    ? F(
                        Messages.NotificationNewMessageManyBody,
                        args.Count.Value,
                        Text(args.Preview, string.Empty)
                    )
                    : Text(args.Preview, Messages.NotificationNewMessageFallback)
            ),
            NotificationType.DocumentProcessed => (
                Messages.NotificationDocumentProcessedTitle,
                F(
                    Messages.NotificationDocumentProcessedBody,
                    Text(args.DocumentTitle, string.Empty)
                )
            ),
            NotificationType.GroupClassCancelled => (
                Messages.NotificationGroupClassCancelledTitle,
                F(Messages.NotificationGroupClassCancelledBody, subject, time)
            ),
            NotificationType.LectureSummaryReady => (
                Messages.NotificationLectureSummaryTitle,
                F(Messages.NotificationLectureSummaryBody, Text(args.SubjectName, string.Empty))
            ),
            NotificationType.SessionReviewReady => (
                Messages.NotificationSessionReviewReadyTitle,
                F(Messages.NotificationSessionReviewReadyBody, Text(args.SubjectName, string.Empty))
            ),
            NotificationType.SessionReviewFailed => (
                Messages.NotificationSessionReviewFailedTitle,
                F(
                    Messages.NotificationSessionReviewFailedBody,
                    Text(args.SubjectName, string.Empty),
                    Text(args.Reason, string.Empty)
                )
            ),
            NotificationType.DocumentFailed => (
                Messages.NotificationDocumentFailedTitle,
                F(Messages.NotificationDocumentFailedBody, Text(args.DocumentTitle, string.Empty))
            ),
            NotificationType.BadgeEarned => (
                Messages.NotificationBadgeEarnedTitle,
                F(Messages.NotificationBadgeEarnedBody, Text(args.BadgeName, string.Empty))
            ),
            NotificationType.AssignmentAssigned => (
                Messages.NotificationAssignmentAssignedTitle,
                F(
                    Messages.NotificationAssignmentAssignedBody,
                    actor,
                    Text(args.AssignmentTitle, string.Empty),
                    args.DueAt is { } dueAt ? Time(dueAt, timeZone) : string.Empty
                )
            ),
            NotificationType.AssignmentSubmitted => (
                Messages.NotificationAssignmentSubmittedTitle,
                F(
                    Messages.NotificationAssignmentSubmittedBody,
                    actor,
                    Text(args.AssignmentTitle, string.Empty),
                    subject
                )
            ),
            NotificationType.AssignmentGraded => (
                Messages.NotificationAssignmentGradedTitle,
                F(
                    Messages.NotificationAssignmentGradedBody,
                    actor,
                    Text(args.AssignmentTitle, string.Empty),
                    Score(args.Score ?? 0m)
                )
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };

        var builder = new StringBuilder(body);
        if (args.RefundAmount is { } refund && refund > 0m)
        {
            builder.Append(' ').Append(F(Messages.NotificationRefundSuffix, Money(refund)));
        }

        if (!string.IsNullOrWhiteSpace(args.Reason))
        {
            builder.Append(' ').Append(F(Messages.NotificationReasonSuffix, args.Reason.Trim()));
        }

        return (
            Truncate(title, Notification.TitleMaxLength),
            Truncate(builder.ToString(), Notification.BodyMaxLength)
        );
    }

    /// <summary>Đoạn xem trước tin nhắn: văn bản rút gọn; ảnh/tệp ⇒ nhãn.</summary>
    public static string Preview(MessageType type, string? content, string? fileName) =>
        type switch
        {
            MessageType.Image => Messages.NotificationPreviewImage,
            MessageType.File => F(Messages.NotificationPreviewFile, Text(fileName, string.Empty)),
            _ => Truncate(
                (content ?? string.Empty).ReplaceLineEndings(" ").Trim(),
                PreviewMaxLength
            ),
        };

    public static string Time(DateTimeOffset value, TimeZoneInfo timeZone) =>
        TimeZoneInfo
            .ConvertTime(value, timeZone)
            .ToString("HH:mm dd/MM/yyyy", CultureInfo.InvariantCulture);

    private static readonly NumberFormatInfo ScoreFormat = NumberFormatInfo.ReadOnly(
        new NumberFormatInfo { NumberDecimalSeparator = "," }
    );

    /// <summary>Điểm thang 10 dạng <c>7,5</c> hoặc <c>8</c>.</summary>
    public static string Score(decimal score) => score.ToString("0.##", ScoreFormat);

    public static string Money(decimal amount) => TutorValidation.Vnd(amount) + " đ";

    private static string F(string template, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, template, args);

    private static string Text(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static string Truncate(string value, int max) =>
        value.Length <= max ? value : string.Concat(value.AsSpan(0, max - 1), "…");
}
