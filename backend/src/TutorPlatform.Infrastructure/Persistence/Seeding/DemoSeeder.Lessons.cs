using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Text;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Đợt 8 — dữ liệu demo BỀN cho các tính năng lớp học/AI (còn nguyên sau <c>demo-local.sh --reset</c>, không cần chuẩn bị tay):
/// <list type="bullet">
/// <item>Buổi Toán gần nhất ĐÃ XONG của Minh Anh với cô Lan có lời giảng (như Whisper chép, đã chuẩn hoá thuật ngữ) +
/// tóm tắt tự động + thông báo "đã có tóm tắt" ⇒ bấm "Tạo bài ôn từ buổi này" là chạy được ngay (Đợt 2, 7, 8).</item>
/// <item>Bộ thẻ + quiz "bài ôn mẫu" của chính buổi đó (phương án dự phòng khi AI chậm lúc demo).</item>
/// <item>Vài phiên học tập trung đã xong + một phiên "héo" (Đợt 4).</item>
/// </list>
/// Idempotent theo dữ liệu: đã có lời giảng ở buổi đó thì bỏ qua lời giảng; tóm tắt/thẻ/quiz theo (chủ, loại, tiêu đề);
/// phiên tập trung chỉ thêm khi học viên chưa có phiên nào.
/// </summary>
public sealed partial class DemoSeeder
{
    /// <summary>Tiêu đề phần "chủ đề" của bài ôn mẫu — khác bài ôn sinh thật ("Thẻ ôn buổi học: Toán").</summary>
    public const string SampleReviewTopic = "Toán (bài ôn mẫu)";

    // Cùng chữ với Messages.AiStudyTitleSummary / AiReviewTitleFlashcards / AiReviewTitleQuiz (resource nội bộ của Application).
    private const string SummaryTitle = "Tóm tắt buổi học";
    private const string ReviewCardsTitle = "Thẻ ôn buổi học";
    private const string ReviewQuizTitle = "Quiz ôn buổi học";

    /// <summary>Lời giảng mẫu, viết như Whisper chép (âm đọc "đen ta", "bình phương"...); lưu qua <see cref="MathTerms"/> như thật.</summary>
    public static readonly IReadOnlyList<string> DemoLecture =
    [
        "Hôm nay mình học phương trình bậc hai a x bình phương cộng b x cộng c bằng không với a khác không.",
        "Đầu tiên ta tính đen ta bằng b bình phương trừ bốn a c.",
        "Nếu đen ta lớn hơn không thì phương trình có hai nghiệm phân biệt, nếu đen ta bằng không thì có nghiệm kép.",
        "Gộp lại, phương trình có nghiệm khi và chỉ khi đen ta lớn hơn hoặc bằng không. Đen ta nhỏ hơn không thì vô nghiệm.",
        "Công thức nghiệm: x bằng trừ b cộng trừ căn đen ta tất cả chia hai a.",
        "Ví dụ hai x bình phương trừ bảy x cộng ba bằng không. Đen ta bằng bốn mươi chín trừ hai mươi bốn bằng hai mươi lăm, căn đen ta bằng năm.",
        "Vậy hai nghiệm là x bằng ba và x bằng một phần hai.",
        "Định lý vi ét: tổng hai nghiệm bằng trừ b chia a, tích hai nghiệm bằng c chia a. Kiểm tra lại: ba cộng một phần hai bằng bảy phần hai.",
        "Lỗi hay gặp nhất là quên đổi dấu của b khi thế vào công thức, các em nhớ cẩn thận nhé.",
        "Bài về nhà: làm bài hai mươi, hai mươi mốt trang bốn mươi lăm sách giáo khoa.",
    ];

    private static readonly SummaryDto DemoSummary = new(
        [
            "Phương trình bậc hai ax² + bx + c = 0 (a ≠ 0) giải bằng biệt thức Δ = b² − 4ac.",
            "Δ > 0: hai nghiệm phân biệt; Δ = 0: nghiệm kép; Δ < 0: vô nghiệm. Có nghiệm khi và chỉ khi Δ ≥ 0.",
            "Công thức nghiệm: x = (−b ± √Δ) / (2a).",
            "Ví dụ 2x² − 7x + 3 = 0 có Δ = 25, hai nghiệm x = 3 và x = 1/2.",
            "Hệ thức Vi-ét: x₁ + x₂ = −b/a, x₁·x₂ = c/a — dùng để kiểm tra nghiệm.",
        ],
        [
            new("Biệt thức Δ", "Δ = b² − 4ac, quyết định số nghiệm của phương trình bậc hai."),
            new("Nghiệm kép", "Hai nghiệm trùng nhau, xảy ra khi Δ = 0, x = −b/(2a)."),
            new("Hệ thức Vi-ét", "Liên hệ tổng và tích hai nghiệm với các hệ số a, b, c."),
        ],
        ["Làm bài 20, 21 trang 45 sách giáo khoa."],
        [1]
    );

    private static readonly FlashcardDeckDto DemoReviewCards = new([
        new("Công thức biệt thức Δ của ax² + bx + c = 0?", "Δ = b² − 4ac."),
        new("Phương trình bậc hai có nghiệm khi nào?", "Khi Δ ≥ 0."),
        new("Δ > 0 thì phương trình có mấy nghiệm?", "Hai nghiệm phân biệt."),
        new("Δ = 0 thì nghiệm kép bằng bao nhiêu?", "x = −b / (2a)."),
        new("Công thức nghiệm khi Δ ≥ 0?", "x = (−b ± √Δ) / (2a)."),
        new("2x² − 7x + 3 = 0 có hai nghiệm nào?", "x = 3 và x = 1/2 (Δ = 25)."),
        new("Hệ thức Vi-ét: x₁ + x₂ = ?", "−b / a."),
        new("Lỗi hay gặp khi dùng công thức nghiệm?", "Quên đổi dấu của b khi thế vào."),
    ]);

    private static readonly QuizDto DemoReviewQuiz = new([
        new(
            "Phương trình 2x² − 7x + 3 = 0 có Δ bằng bao nhiêu?",
            ["25", "24", "49", "1"],
            0,
            "Δ = 49 − 24 = 25."
        ),
        new(
            "Điều kiện để phương trình bậc hai có nghiệm là?",
            ["Δ ≥ 0", "Δ > 0", "Δ < 0", "a = 0"],
            0,
            "Δ > 0 có hai nghiệm phân biệt, Δ = 0 có nghiệm kép; gộp lại là Δ ≥ 0."
        ),
        new(
            "Tổng hai nghiệm của x² − 5x + 6 = 0 là?",
            ["5", "−5", "6", "1"],
            0,
            "Vi-ét: x₁ + x₂ = −b/a = 5."
        ),
        new(
            "Phương trình x² − 6x + 9 = 0 có nghiệm kép bằng?",
            ["3", "−3", "6", "9"],
            0,
            "Δ = 0 nên x = 6/2 = 3."
        ),
    ]);

    private async Task SeedLessonDataAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        if (
            !userIds.TryGetValue(SeedData.Students[0].Email, out var studentId) // Nguyễn Minh Anh
            || !userIds.TryGetValue(SeedData.Tutors[0].Email, out var tutorUserId) // cô Nguyễn Thị Lan
        )
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        var tutorProfileId = await db
            .TutorProfiles.Where(t => t.UserId == tutorUserId)
            .Select(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);
        var math = await db
            .Subjects.Where(s => s.Slug == "toan")
            .Select(s => new { s.Id, s.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (tutorProfileId == Guid.Empty || math is null)
        {
            return;
        }

        // Buổi Toán gần nhất đã kết thúc (đã hoàn thành) của Minh Anh với cô Lan.
        var session = await db
            .Bookings.Where(b =>
                b.StudentId == studentId
                && b.TutorProfileId == tutorProfileId
                && b.SubjectId == math.Id
            )
            .SelectMany(b => b.Sessions)
            .Where(s => s.Status == SessionStatus.Completed && s.EndsAt < now)
            .OrderByDescending(s => s.EndsAt)
            .Select(s => new
            {
                s.Id,
                s.BookingId,
                s.StartsAt,
                s.EndsAt,
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (session is null)
        {
            return;
        }

        var room = ClassroomRoomRef.Session(session.Id);
        var segments = 0;
        if (
            !await db.LectureSegments.AnyAsync(
                s => s.BookingSessionId == session.Id,
                cancellationToken
            )
        )
        {
            // Mỗi đoạn ~15 giây, bắt đầu 5 phút sau giờ vào lớp.
            var at = session.StartsAt.AddMinutes(5);
            foreach (var spoken in DemoLecture)
            {
                db.LectureSegments.Add(
                    LectureSegment.Create(
                        room,
                        tutorUserId,
                        at,
                        at.AddSeconds(15),
                        MathTerms.Normalize(spoken),
                        at.AddSeconds(20)
                    )
                );
                at = at.AddSeconds(30);
                segments++;
            }
        }

        // Tóm tắt tự động tạo sau giờ học (điều kiện để bài ôn dùng làm nguồn) + thông báo như worker thật.
        var summaryAt = session.EndsAt.AddMinutes(10);
        var items = await EnsureLessonItemAsync(
            studentId,
            session.BookingId,
            StudyItemKind.Summary,
            StudyContentService.Title(SummaryTitle, math.Name),
            StudyItemMapper.Serialize(DemoSummary),
            summaryAt,
            cancellationToken
        );
        if (items > 0)
        {
            var args = new NotificationArgs
            {
                SubjectName = math.Name,
                BookingId = session.BookingId,
                SessionId = session.Id,
            };
            var (title, body) = NotificationContent.Build(
                NotificationType.LectureSummaryReady,
                args,
                bookingSettings.TimeZone
            );
            db.Notifications.Add(
                Notification.Create(
                    studentId,
                    NotificationType.LectureSummaryReady,
                    title,
                    body,
                    NotificationDataDto.From(args).ToJson(),
                    summaryAt
                )
            );
        }

        items += await EnsureLessonItemAsync(
            studentId,
            session.BookingId,
            StudyItemKind.Flashcards,
            StudyContentService.Title(ReviewCardsTitle, SampleReviewTopic),
            StudyItemMapper.Serialize(DemoReviewCards),
            summaryAt.AddMinutes(5),
            cancellationToken
        );
        items += await EnsureLessonItemAsync(
            studentId,
            session.BookingId,
            StudyItemKind.Quiz,
            StudyContentService.Title(ReviewQuizTitle, SampleReviewTopic),
            StudyItemMapper.Serialize(DemoReviewQuiz),
            summaryAt.AddMinutes(5),
            cancellationToken
        );

        items += await SeedHistoryLessonsAsync(studentId, userIds, now, cancellationToken);
        var focus = await SeedFocusAsync(studentId, now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        LogLessonSeeded(segments, items, focus);
    }

    private async Task<int> EnsureLessonItemAsync(
        Guid ownerId,
        Guid bookingId,
        StudyItemKind kind,
        string title,
        string payload,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        if (
            await db.StudyItems.AnyAsync(
                i => i.OwnerId == ownerId && i.Kind == kind && i.Title == title,
                cancellationToken
            )
        )
        {
            return 0;
        }

        db.StudyItems.Add(
            StudyItem.Create(
                ownerId,
                kind,
                bookingId,
                [],
                title,
                payload,
                DemoPromptVersion,
                DemoModel,
                at
            )
        );
        return 1;
    }

    /// <summary>3 phiên tập trung đã xong (3 ngày gần đây) + 1 phiên héo, chỉ khi học viên chưa có phiên nào.</summary>
    private async Task<int> SeedFocusAsync(
        Guid studentId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        if (await db.FocusSessions.AnyAsync(f => f.UserId == studentId, cancellationToken))
        {
            return 0;
        }

        for (var day = 1; day <= 3; day++)
        {
            var start = now.AddDays(-day).AddHours(-2);
            var session = FocusSession.Start(studentId, start);
            session.Complete(session.EndsAt);
            // Đợt 12: cộng XP như luồng thật (trước đây 3 cây mà "Tổng cộng … 0 XP").
            if (
                await gamification.AwardAsync(
                    studentId,
                    XpKind.FocusCompleted,
                    session.Id,
                    new XpContext(Notify: false),
                    cancellationToken
                )
            )
            {
                session.RecordXp(FocusRules.CompletedPoints);
            }

            db.FocusSessions.Add(session);
        }

        var wilted = FocusSession.Start(studentId, now.AddDays(-1).AddHours(-5));
        wilted.Wilt(wilted.StartedAt.AddMinutes(9));
        db.FocusSessions.Add(wilted);
        return 4;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo (Đợt 8): {Segments} đoạn lời giảng, {Items} tóm tắt/bài ôn mẫu, {Focus} phiên tập trung."
    )]
    private partial void LogLessonSeeded(int segments, int items, int focus);
}
