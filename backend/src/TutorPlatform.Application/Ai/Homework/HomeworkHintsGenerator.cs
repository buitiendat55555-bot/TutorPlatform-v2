using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Homework;

/// <summary>Kết quả sinh gợi ý: đầu ra (đáp án có thể đã được thay bằng số máy tính), đã kiểm hay chưa, token dùng.</summary>
public sealed record HomeworkHintsGeneration(
    HomeworkHintsOutput Output,
    bool AnswerChecked,
    bool AnswerReplaced,
    int OutputTokens,
    string? VerifyNote = null
);

/// <summary>
/// Sinh gợi ý bài tập (Đợt 6–7), cùng model (<see cref="AiSettings.HomeworkHintsModel"/> hoặc model chat):
/// <list type="number">
/// <item><b>Lập mô hình</b> (prompt <c>homework-plan</c>): model đặt ẩn, lập phương trình, nêu đại lượng đề hỏi — KHÔNG tự tính.
/// Máy giải (<see cref="HomeworkMath"/>) và thế lại kiểm tra; hệ sai/vô nghiệm ⇒ model sửa 1 lần.</item>
/// <item><b>Đối chiếu đề</b> (prompt <c>homework-verify</c>, Đợt 7, ADR 0025): model viết phép thế bằng số cho từng câu dữ kiện,
/// máy chấm đúng/sai và đòi đủ số liệu của đề. Chỉ qua bước này mới <c>AnswerChecked=true</c>.</item>
/// <item><b>Viết gợi ý</b> (prompt <c>homework-hints</c>): đề + lời giải máy đã kiểm (nếu có). Đáp án model viết thiếu/sai số
/// ⇒ thay bằng đáp án dựng từ số máy tính.</item>
/// </list>
/// Đề không ra số (<c>other</c>) hoặc lập mô hình hỏng sau khi thử lại ⇒ vẫn viết gợi ý như cũ nhưng <c>AnswerChecked=false</c>
/// (app nhắc tự kiểm tra). AI mất kết nối/quá hạn ở lượt 1 ⇒ trả lỗi luôn (lượt 2 cũng sẽ hỏng).
/// Lý do: đo thật Đợt 6 (ai/eval/homework.jsonl, luồng một lượt cũ): qwen2.5 lập phương trình gần đúng nhưng nhẩm sai —
/// 3B đúng 3/10 bài lời văn, 7B 6/10 (ADR 0024).
/// </summary>
public sealed class HomeworkHintsGenerator(
    StructuredGenerator generator,
    IPromptLibrary prompts,
    AiSettings settings
)
{
    public async Task<Result<HomeworkHintsGeneration>> GenerateAsync(
        string problem,
        CancellationToken cancellationToken,
        Action<HomeworkStage>? onStage = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(problem);
        onStage?.Invoke(HomeworkStage.Planning);
        var model = settings.HomeworkHintsModel;
        var tokens = 0;

        var plan = await generator.GenerateAsync(
            [
                new ChatMessage(ChatRole.System, prompts.Get(PromptIds.HomeworkPlan).Content),
                new ChatMessage(ChatRole.User, HomeworkPlanning.PlanMessage(problem)),
            ],
            HomeworkPlanning.PlanSpec,
            cancellationToken,
            model
        );
        HomeworkCheck? check = null;
        if (plan.IsSuccess)
        {
            tokens += plan.Value.OutputTokens;
            // Validator đã giải thử thành công nên Build không lỗi; vẫn phòng thủ: lỗi ⇒ coi như chưa kiểm.
            var built = HomeworkPlanning.Build(plan.Value.Value);
            check = built.IsSuccess ? built.Value : null;
        }
        else if (plan.Error.Code != AiErrors.InvalidOutput.Code)
        {
            return plan.Error;
        }

        // Đợt 7: máy giải đúng hệ model lập, nhưng hệ có thể sai đề ⇒ một lượt đối chiếu từng câu dữ kiện (máy chấm đúng/sai).
        HomeworkVerdict? verdict = null;
        if (check is not null)
        {
            onStage?.Invoke(HomeworkStage.Verifying);
            var verify = await generator.GenerateAsync(
                [
                    new ChatMessage(ChatRole.System, prompts.Get(PromptIds.HomeworkVerify).Content),
                    new ChatMessage(ChatRole.User, HomeworkVerification.Message(problem, check)),
                ],
                HomeworkVerification.SpecFor(problem),
                cancellationToken,
                model
            );
            if (verify.IsSuccess)
            {
                tokens += verify.Value.OutputTokens;
                verdict = HomeworkVerification.Judge(problem, verify.Value.Value);
            }
            else if (verify.Error.Code != AiErrors.InvalidOutput.Code)
            {
                return verify.Error;
            }
            else
            {
                verdict = HomeworkVerdict.Unsure("lượt đối chiếu trả JSON sai sau khi thử lại");
            }
        }

        onStage?.Invoke(HomeworkStage.Writing);
        var hints = await generator.GenerateAsync(
            [
                new ChatMessage(ChatRole.System, prompts.Get(PromptIds.HomeworkHints).Content),
                new ChatMessage(ChatRole.User, HomeworkPlanning.HintsMessage(problem, check)),
            ],
            HomeworkSchemas.HintsSpec,
            cancellationToken,
            model
        );
        if (hints.IsFailure)
        {
            return hints.Error;
        }

        tokens += hints.Value.OutputTokens;
        var output = hints.Value.Value;
        var replaced = check is not null && !check.AnswerMentionsAll(output.Answer);
        if (replaced)
        {
            output = output with { Answer = check!.Answer() };
        }

        return new HomeworkHintsGeneration(
            output,
            verdict?.Verified == true,
            replaced,
            tokens,
            verdict?.Reason
        );
    }
}
