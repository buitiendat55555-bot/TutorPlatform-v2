using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Đợt 18 — lịch sử học của Minh Anh: ngoài buổi Toán (Đợt 8), buổi Hoá với thầy Phúc và buổi IELTS với thầy Quân đã
/// xong cũng có tóm tắt + thẻ ôn (<see cref="SeedData.HistoryLessons"/>), để mục "Ôn tập" không chỉ có một môn.
/// Idempotent theo (chủ, loại, tiêu đề) như <see cref="EnsureLessonItemAsync"/>.
/// </summary>
public sealed partial class DemoSeeder
{
    private static readonly Dictionary<
        string,
        (SummaryDto Summary, FlashcardDeckDto Cards)
    > HistoryLessonContent = new()
    {
        ["hoa-hoc"] = (
            new SummaryDto(
                [
                    "Phản ứng oxi hoá – khử: chất khử nhường electron (số oxi hoá tăng), chất oxi hoá nhận electron (số oxi hoá giảm).",
                    "Cân bằng bằng phương pháp thăng bằng electron: tổng electron nhường bằng tổng electron nhận.",
                    "Ví dụ Fe + CuSO₄ → FeSO₄ + Cu: Fe nhường 2e, Cu²⁺ nhận 2e.",
                    "Kiểm tra lại bằng số nguyên tử mỗi nguyên tố ở hai vế.",
                ],
                [
                    new("Chất khử", "Chất nhường electron, số oxi hoá tăng sau phản ứng."),
                    new("Chất oxi hoá", "Chất nhận electron, số oxi hoá giảm sau phản ứng."),
                ],
                ["Cân bằng 5 phương trình ở phiếu bài tập số 3."],
                []
            ),
            new FlashcardDeckDto([
                new("Chất khử là chất thế nào?", "Nhường electron, số oxi hoá tăng."),
                new("Chất oxi hoá là chất thế nào?", "Nhận electron, số oxi hoá giảm."),
                new("Nguyên tắc thăng bằng electron?", "Tổng e nhường = tổng e nhận."),
                new("Trong Fe + CuSO₄, chất nào bị khử?", "Cu²⁺ (nhận 2e thành Cu)."),
                new("Số oxi hoá của O trong hầu hết hợp chất?", "−2."),
                new(
                    "Bước cuối khi cân bằng phương trình?",
                    "Kiểm tra số nguyên tử mỗi nguyên tố ở hai vế."
                ),
            ])
        ),
        ["ielts"] = (
            new SummaryDto(
                [
                    "Writing Task 2: mở bài 2 câu — diễn đạt lại đề và nêu rõ quan điểm.",
                    "Mỗi đoạn thân bài một ý chính, có giải thích và ví dụ cụ thể.",
                    "Dùng từ nối đa dạng: however, in addition, as a result, for instance.",
                    "Kết bài tóm lại quan điểm, không thêm ý mới.",
                ],
                [
                    new("Paraphrase", "Diễn đạt lại ý của đề bằng từ và cấu trúc khác."),
                    new("Topic sentence", "Câu chủ đề nêu ý chính ở đầu mỗi đoạn."),
                ],
                ["Viết một bài Task 2 về chủ đề online learning, 250 từ."],
                []
            ),
            new FlashcardDeckDto([
                new("Mở bài Task 2 gồm mấy phần?", "Diễn đạt lại đề + nêu quan điểm."),
                new("Topic sentence là gì?", "Câu nêu ý chính ở đầu đoạn."),
                new("Từ nối để thêm ý?", "In addition, moreover, furthermore."),
                new("Từ nối để đưa ví dụ?", "For instance, for example."),
                new("Kết bài có thêm ý mới không?", "Không, chỉ tóm lại quan điểm."),
                new("Task 2 cần tối thiểu bao nhiêu từ?", "250 từ."),
            ])
        ),
    };

    /// <summary>Tóm tắt + thẻ ôn cho các buổi trong <see cref="SeedData.HistoryLessons"/>; trả số mục đã thêm.</summary>
    private async Task<int> SeedHistoryLessonsAsync(
        Guid studentId,
        Dictionary<string, Guid> userIds,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var added = 0;
        foreach (var (tutorEmail, subjectSlug) in SeedData.HistoryLessons)
        {
            if (
                !userIds.TryGetValue(tutorEmail, out var tutorUserId)
                || !HistoryLessonContent.TryGetValue(subjectSlug, out var content)
            )
            {
                continue;
            }

            var lesson = await (
                from b in db.Bookings
                join t in db.TutorProfiles on b.TutorProfileId equals t.Id
                join subj in db.Subjects on b.SubjectId equals subj.Id
                from s in b.Sessions
                where
                    b.StudentId == studentId
                    && t.UserId == tutorUserId
                    && subj.Slug == subjectSlug
                    && s.Status == SessionStatus.Completed
                    && s.EndsAt < now
                orderby s.EndsAt descending
                select new
                {
                    b.Id,
                    SubjectName = subj.Name,
                    s.EndsAt,
                }
            ).FirstOrDefaultAsync(cancellationToken);
            if (lesson is null)
            {
                continue;
            }

            var at = lesson.EndsAt.AddMinutes(10);
            added += await EnsureLessonItemAsync(
                studentId,
                lesson.Id,
                StudyItemKind.Summary,
                StudyContentService.Title(SummaryTitle, lesson.SubjectName),
                StudyItemMapper.Serialize(content.Summary),
                at,
                cancellationToken
            );
            added += await EnsureLessonItemAsync(
                studentId,
                lesson.Id,
                StudyItemKind.Flashcards,
                StudyContentService.Title(ReviewCardsTitle, lesson.SubjectName),
                StudyItemMapper.Serialize(content.Cards),
                at.AddMinutes(5),
                cancellationToken
            );
        }

        return added;
    }
}
