using FluentValidation;

namespace TutorPlatform.Application.Ai.Study.Schemas;

/// <summary>
/// Kiểm đầu ra của model (không phải đầu vào người dùng): sai ⇒ <c>StructuredGenerator</c> thử lại, kèm danh sách lỗi này trong
/// tin bổ sung. Câu thông báo là chỉ dẫn cho model, không hiển thị cho người dùng.
/// </summary>
internal static class StudyRules
{
    public const int QuestionMax = 500;
    public const int OptionMax = 200;
    public const int ExplanationMax = 600;
    public const int FrontMax = 200;
    public const int BackMax = 400;
    public const int PointMax = 400;
    public const int TermMax = 100;
    public const int MeaningMax = 400;
    public const int FocusMax = 200;
    public const int TaskTitleMax = 200;
    public const int TipMax = 300;

    public static IRuleBuilderOptions<T, int?> ValidCitation<T>(
        this IRuleBuilder<T, int?> rule,
        int sourceCount
    ) =>
        rule.Must(c => c is null || (c >= 1 && c <= sourceCount))
            .WithMessage(
                sourceCount == 0
                    ? "Không có tài liệu nguồn nên không được ghi citation."
                    : $"citation phải là số thứ tự đoạn nguồn từ 1 đến {sourceCount} hoặc bỏ trống."
            );

    public static IRuleBuilderOptions<T, string> Text<T>(
        this IRuleBuilder<T, string> rule,
        int max
    ) =>
        rule.Must(s => !string.IsNullOrWhiteSpace(s))
            .WithMessage("Không được để trống.")
            .Must(s => s is null || s.Length <= max)
            .WithMessage(
                (_, s) => $"Quá dài: {s?.Length} ký tự, tối đa {max} ký tự. Hãy viết ngắn lại."
            );

    public static bool AllText(IReadOnlyList<string>? items, int max) =>
        items is null || items.All(s => !string.IsNullOrWhiteSpace(s) && s.Length <= max);
}

public sealed class QuizDtoValidator : AbstractValidator<QuizDto>
{
    public QuizDtoValidator(int sourceCount, int minQuestions, int maxQuestions)
    {
        RuleFor(x => x.Questions)
            .NotNull()
            .WithMessage("Thiếu danh sách questions.")
            .Must(q => q is null || (q.Count >= minQuestions && q.Count <= maxQuestions))
            .WithMessage(
                minQuestions == maxQuestions
                    ? $"Phải có đúng {maxQuestions} câu hỏi."
                    : $"Phải có từ {minQuestions} đến {maxQuestions} câu hỏi."
            );
        RuleForEach(x => x.Questions)
            .SetValidator(new QuizQuestionValidator(sourceCount))
            .When(x => x.Questions is not null);
    }
}

public sealed class QuizQuestionValidator : AbstractValidator<QuizQuestionDto>
{
    public QuizQuestionValidator(int sourceCount)
    {
        RuleFor(x => x.Question).Text(StudyRules.QuestionMax);
        RuleFor(x => x.Explanation).Text(StudyRules.ExplanationMax);
        RuleFor(x => x.Options)
            .NotNull()
            .WithMessage("Thiếu options.")
            .Must(o => o is null || o.Count == 4)
            .WithMessage("Phải có đúng 4 lựa chọn.")
            .Must(o => StudyRules.AllText(o, StudyRules.OptionMax))
            .WithMessage($"Mỗi lựa chọn không rỗng và tối đa {StudyRules.OptionMax} ký tự.")
            .Must(o =>
                o is null
                || o.Where(s => s is not null)
                    .Select(s => s.Trim().ToUpperInvariant())
                    .Distinct(StringComparer.Ordinal)
                    .Count() == o.Count
            )
            .WithMessage("Các lựa chọn không được trùng nhau.");
        RuleFor(x => x.CorrectIndex)
            .InclusiveBetween(0, 3)
            .WithMessage("correctIndex phải từ 0 đến 3.");
        RuleFor(x => x.Citation).ValidCitation(sourceCount);
    }
}

public sealed class FlashcardDeckValidator : AbstractValidator<FlashcardDeckDto>
{
    public FlashcardDeckValidator(int sourceCount, int minCards, int maxCards)
    {
        RuleFor(x => x.Cards)
            .NotNull()
            .WithMessage("Thiếu danh sách cards.")
            .Must(c => c is null || (c.Count >= minCards && c.Count <= maxCards))
            .WithMessage(
                minCards == maxCards
                    ? $"Phải có đúng {maxCards} thẻ."
                    : $"Phải có từ {minCards} đến {maxCards} thẻ."
            )
            .Must(c =>
                c is null
                || c.Where(x => x?.Front is not null)
                    .Select(x => x.Front.Trim().ToUpperInvariant())
                    .Distinct(StringComparer.Ordinal)
                    .Count() == c.Count(x => x?.Front is not null)
            )
            .WithMessage("Mặt trước của các thẻ không được trùng nhau.");
        RuleForEach(x => x.Cards)
            .ChildRules(card =>
            {
                card.RuleFor(x => x.Front).Text(StudyRules.FrontMax);
                card.RuleFor(x => x.Back).Text(StudyRules.BackMax);
                card.RuleFor(x => x.Citation).ValidCitation(sourceCount);
            })
            .When(x => x.Cards is not null);
    }
}

public sealed class SummaryDtoValidator : AbstractValidator<SummaryDto>
{
    public SummaryDtoValidator(int sourceCount)
    {
        RuleFor(x => x.KeyPoints)
            .NotNull()
            .WithMessage("Thiếu keyPoints.")
            .Must(p => p is null || p.Count is >= 3 and <= 7)
            .WithMessage("keyPoints phải có từ 3 đến 7 ý.")
            .Must(p => StudyRules.AllText(p, StudyRules.PointMax))
            .WithMessage($"Mỗi ý không rỗng và tối đa {StudyRules.PointMax} ký tự.");
        RuleFor(x => x.Terms)
            .NotNull()
            .WithMessage("Thiếu terms (có thể là mảng rỗng).")
            .Must(t => t is null || t.Count <= 10)
            .WithMessage("terms tối đa 10 mục.");
        RuleForEach(x => x.Terms)
            .ChildRules(term =>
            {
                term.RuleFor(x => x.Term).Text(StudyRules.TermMax);
                term.RuleFor(x => x.Meaning).Text(StudyRules.MeaningMax);
            })
            .When(x => x.Terms is not null);
        RuleFor(x => x.Homework)
            .NotNull()
            .WithMessage("Thiếu homework (có thể là mảng rỗng).")
            .Must(h => h is null || h.Count <= 5)
            .WithMessage("homework tối đa 5 bài.")
            .Must(h => StudyRules.AllText(h, StudyRules.PointMax))
            .WithMessage($"Mỗi bài tập không rỗng và tối đa {StudyRules.PointMax} ký tự.");
        RuleFor(x => x.Citations)
            .NotNull()
            .WithMessage("Thiếu citations (có thể là mảng rỗng).")
            .Must(c => c is null || c.All(i => i >= 1 && i <= sourceCount))
            .WithMessage(
                sourceCount == 0
                    ? "Không có tài liệu nguồn nên citations phải rỗng."
                    : $"citations chỉ gồm số từ 1 đến {sourceCount}."
            );
    }
}

public sealed class StudyPlanDtoValidator : AbstractValidator<StudyPlanDto>
{
    public StudyPlanDtoValidator(int weeks)
    {
        RuleFor(x => x.Weeks)
            .NotNull()
            .WithMessage("Thiếu weeks.")
            .Must(w => w is null || w.Count == weeks)
            .WithMessage($"Phải có đúng {weeks} tuần.")
            .Must(w => w is null || w.Select((x, i) => x?.Week == i + 1).All(b => b))
            .WithMessage("Trường week phải đánh số liên tiếp từ 1.");
        RuleForEach(x => x.Weeks)
            .ChildRules(week =>
            {
                week.RuleFor(x => x.Focus).Text(StudyRules.FocusMax);
                week.RuleFor(x => x.Tasks)
                    .NotNull()
                    .WithMessage("Thiếu tasks.")
                    .Must(t => t is null || t.Count is >= 1 and <= 8)
                    .WithMessage("Mỗi tuần có từ 1 đến 8 việc.");
                week.RuleForEach(x => x.Tasks)
                    .ChildRules(task =>
                    {
                        task.RuleFor(x => x.Title).Text(StudyRules.TaskTitleMax);
                        task.RuleFor(x => x.Minutes)
                            .InclusiveBetween(10, 600)
                            .WithMessage("minutes phải từ 10 đến 600.");
                        task.RuleFor(x => x.Kind)
                            .Must(k => k is not null && StudySchemas.TaskKinds.Contains(k))
                            .WithMessage("kind phải là study, practice, review hoặc test.");
                    })
                    .When(x => x.Tasks is not null);
            })
            .When(x => x.Weeks is not null);
        RuleFor(x => x.Tips)
            .NotNull()
            .WithMessage("Thiếu tips (có thể là mảng rỗng).")
            .Must(t => t is null || t.Count <= 5)
            .WithMessage("tips tối đa 5 mục.")
            .Must(t => StudyRules.AllText(t, StudyRules.TipMax))
            .WithMessage($"Mỗi mẹo không rỗng và tối đa {StudyRules.TipMax} ký tự.");
    }
}
