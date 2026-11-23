using System.Text.RegularExpressions;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.QuizBattle;

/// <summary>
/// Câu hỏi trắc nghiệm của ngân hàng Quiz Battle: 4 lựa chọn, một đáp án đúng, có giải thích. <see cref="SubjectKey"/>
/// là slug môn (khớp <c>Subject.Slug</c> của danh mục, không có khoá ngoại). Admin ngừng dùng bằng
/// <see cref="Deactivate"/> thay vì xoá, để đáp án đã lưu của các trận cũ vẫn trỏ về câu hỏi.
/// </summary>
public sealed partial class QuizBattleQuestion : AuditableEntity
{
    public const int KeyMaxLength = 50;
    public const int TextMaxLength = 500;
    public const int OptionMaxLength = 200;
    public const int ExplanationMaxLength = 500;

    private QuizBattleQuestion() { }

    public string SubjectKey { get; private set; } = string.Empty;

    /// <summary>Cấp học (slug) hoặc <c>null</c> nếu dùng chung.</summary>
    public string? GradeLevelKey { get; private set; }

    public string Text { get; private set; } = string.Empty;

    /// <summary>Đúng <see cref="QuizBattleScoring.OptionCount"/> lựa chọn.</summary>
    public string[] Options { get; private set; } = [];

    /// <summary>Chỉ số (0-3) của đáp án đúng trong <see cref="Options"/>.</summary>
    public int CorrectIndex { get; private set; }

    public string Explanation { get; private set; } = string.Empty;

    public bool IsActive { get; private set; } = true;

    public static QuizBattleQuestion Create(
        string? subjectKey,
        string? gradeLevelKey,
        string? text,
        IEnumerable<string>? options,
        int correctIndex,
        string? explanation
    )
    {
        var question = new QuizBattleQuestion { IsActive = true };
        question.SetContent(subjectKey, gradeLevelKey, text, options, correctIndex, explanation);
        return question;
    }

    /// <summary>Thay toàn bộ nội dung (không đổi <see cref="IsActive"/>).</summary>
    public void SetContent(
        string? subjectKey,
        string? gradeLevelKey,
        string? text,
        IEnumerable<string>? options,
        int correctIndex,
        string? explanation
    )
    {
        var subject = NormalizeKey(
            subjectKey,
            "quiz_battle.invalid_subject",
            DomainMessages.QuizBattleInvalidSubject,
            required: true
        )!;
        var grade = NormalizeKey(
            gradeLevelKey,
            "quiz_battle.invalid_grade",
            DomainMessages.QuizBattleInvalidGrade,
            required: false
        );
        var newText = DomainGuard.RequiredText(
            text,
            TextMaxLength,
            "quiz_battle.invalid_text",
            DomainMessages.QuizBattleInvalidText
        );
        var list = (options ?? []).Select(o => o?.Trim() ?? string.Empty).ToArray();
        if (
            list.Length != QuizBattleScoring.OptionCount
            || list.Any(o => o.Length == 0 || o.Length > OptionMaxLength)
            || list.Distinct(StringComparer.OrdinalIgnoreCase).Count() != list.Length
        )
        {
            throw new DomainException(
                "quiz_battle.invalid_options",
                DomainMessages.QuizBattleInvalidOptions
            );
        }

        if (correctIndex < 0 || correctIndex >= QuizBattleScoring.OptionCount)
        {
            throw new DomainException(
                "quiz_battle.invalid_correct_index",
                DomainMessages.QuizBattleInvalidCorrectIndex
            );
        }

        var newExplanation = DomainGuard.RequiredText(
            explanation,
            ExplanationMaxLength,
            "quiz_battle.invalid_explanation",
            DomainMessages.QuizBattleInvalidExplanation
        );

        SubjectKey = subject;
        GradeLevelKey = grade;
        Text = newText;
        Options = list;
        CorrectIndex = correctIndex;
        Explanation = newExplanation;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    /// <summary>Khoá hợp lệ: chữ thường không dấu, số, nối bằng gạch ngang, tối đa <see cref="KeyMaxLength"/>.</summary>
    public static bool IsValidKey(string? key) =>
        key is { Length: > 0 and <= KeyMaxLength } && KeyRegex().IsMatch(key);

    private static string? NormalizeKey(string? key, string code, string message, bool required)
    {
        var trimmed = key?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(trimmed))
        {
            return required ? throw new DomainException(code, message) : null;
        }

        return IsValidKey(trimmed) ? trimmed : throw new DomainException(code, message);
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyRegex();
}
