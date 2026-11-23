using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Dữ liệu tham chiếu bắt buộc cho mọi môi trường: 3 vai trò, danh mục môn học và cấp học (<see cref="SeedData"/>).
/// Idempotent: chỉ thêm bản ghi chưa có (vai trò theo tên, môn/cấp học theo slug), không sửa bản ghi đã có (admin
/// có thể đã đổi tên/ẩn môn).
/// </summary>
public sealed partial class ReferenceDataSeeder(
    AppDbContext db,
    RoleManager<AppRole> roleManager,
    ILogger<ReferenceDataSeeder> logger
)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var roles = await SeedRolesAsync();

        var existingSubjects = await db.Subjects.Select(s => s.Slug).ToListAsync(cancellationToken);
        var newSubjects = SeedData
            .Subjects.Where(s => !existingSubjects.Contains(s.Slug))
            .Select(s => Subject.Create(s.Name, s.Slug))
            .ToList();
        db.Subjects.AddRange(newSubjects);

        var existingGrades = await db
            .GradeLevels.Select(g => g.Slug)
            .ToListAsync(cancellationToken);
        var newGrades = SeedData
            .GradeLevels.Where(g => !existingGrades.Contains(g.Slug))
            .Select(g => GradeLevel.Create(g.Name, g.Slug, g.SortOrder))
            .ToList();
        db.GradeLevels.AddRange(newGrades);

        var newQuestions = await SeedQuizBattleQuestionsAsync(cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        LogSeeded(roles, newSubjects.Count, newGrades.Count);
        LogQuizSeeded(newQuestions);
    }

    /// <summary>Câu hỏi Quiz Battle mẫu: chỉ thêm câu chưa có (so theo nội dung), không sửa câu admin đã chỉnh.</summary>
    private async Task<int> SeedQuizBattleQuestionsAsync(CancellationToken cancellationToken)
    {
        var texts = QuizBattleSeedData.Questions.Select(q => q.Text).ToList();
        var existing = (
            await db
                .QuizBattleQuestions.Where(q => texts.Contains(q.Text))
                .Select(q => q.Text)
                .ToListAsync(cancellationToken)
        ).ToHashSet(StringComparer.Ordinal);
        var added = QuizBattleSeedData
            .Questions.Where(q => !existing.Contains(q.Text))
            .Select(q =>
                QuizBattleQuestion.Create(
                    q.SubjectKey,
                    q.GradeLevelKey,
                    q.Text,
                    q.Options,
                    q.CorrectIndex,
                    q.Explanation
                )
            )
            .ToList();
        db.QuizBattleQuestions.AddRange(added);
        return added.Count;
    }

    private async Task<int> SeedRolesAsync()
    {
        var created = 0;
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new AppRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Không tạo được vai trò '{role}': "
                        + string.Join("; ", result.Errors.Select(e => e.Code))
                );
            }

            created++;
        }

        return created;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed danh mục: thêm {Roles} vai trò, {Subjects} môn học, {GradeLevels} cấp học."
    )]
    private partial void LogSeeded(int roles, int subjects, int gradeLevels);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Seed danh mục: thêm {Questions} câu hỏi Quiz Battle."
    )]
    private partial void LogQuizSeeded(int questions);
}
