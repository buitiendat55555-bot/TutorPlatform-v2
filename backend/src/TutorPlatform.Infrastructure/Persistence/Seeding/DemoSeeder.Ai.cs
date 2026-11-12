using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    private const string DemoPromptVersion = "demo-seed";
    private const string DemoModel = "demo";

    /// <summary>
    /// Dữ liệu trợ giảng mẫu (GĐ8) cho từng học viên demo: ghi chú học tập, 1 quiz, 1 bộ flashcard. Idempotent: ghi chú theo
    /// (chủ, SHA-256 nội dung), nội dung sinh sẵn theo (chủ, loại, tiêu đề). Ghi chú ở trạng thái chờ — worker tài liệu sẽ
    /// chia đoạn + embedding khi máy chạy mô hình sẵn sàng (không cần AI để seed).
    /// </summary>
    private async Task SeedAiAsync(
        Dictionary<string, Guid> userIds,
        CancellationToken cancellationToken
    )
    {
        var now = timeProvider.GetUtcNow();
        var notes = 0;
        var items = 0;
        foreach (var seed in AiDemoData.PerStudent)
        {
            if (!userIds.TryGetValue(seed.StudentEmail, out var ownerId))
            {
                continue;
            }

            var documentIds = new List<Guid>();
            foreach (var note in seed.Notes)
            {
                var sha = Convert.ToHexStringLower(
                    SHA256.HashData(Encoding.UTF8.GetBytes(note.Text))
                );
                var existing = await db
                    .LearningDocuments.Where(d => d.OwnerId == ownerId && d.Sha256 == sha)
                    .Select(d => d.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                if (existing != Guid.Empty)
                {
                    documentIds.Add(existing);
                    continue;
                }

                var document = LearningDocument.CreateNote(
                    ownerId,
                    null,
                    note.Title,
                    note.Text,
                    sha,
                    now
                );
                db.LearningDocuments.Add(document);
                documentIds.Add(document.Id);
                notes++;
            }

            items += await EnsureStudyItemAsync(
                ownerId,
                StudyItemKind.Quiz,
                seed.QuizTitle,
                StudyItemMapper.Serialize(seed.Quiz),
                documentIds,
                now,
                cancellationToken
            );
            items += await EnsureStudyItemAsync(
                ownerId,
                StudyItemKind.Flashcards,
                seed.FlashcardsTitle,
                StudyItemMapper.Serialize(seed.Flashcards),
                documentIds,
                now,
                cancellationToken
            );
            await db.SaveChangesAsync(cancellationToken);
        }

        LogAiSeeded(notes, items);
    }

    private async Task<int> EnsureStudyItemAsync(
        Guid ownerId,
        StudyItemKind kind,
        string title,
        string payload,
        List<Guid> documentIds,
        DateTimeOffset now,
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
                null,
                documentIds,
                title,
                payload,
                DemoPromptVersion,
                DemoModel,
                now
            )
        );
        return 1;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed demo: thêm {Notes} ghi chú học tập, {Items} quiz/flashcard mẫu."
    )]
    private partial void LogAiSeeded(int notes, int items);
}
