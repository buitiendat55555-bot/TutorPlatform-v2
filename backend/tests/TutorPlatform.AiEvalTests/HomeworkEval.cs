using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Homework;

namespace TutorPlatform.AiEvalTests;

/// <summary>Bài toán lời văn có đáp số (ai/eval/homework.jsonl): <c>expected</c> là mọi số phải có trong đáp án cuối.</summary>
public sealed record HomeworkCase(
    string Id,
    int Grade,
    string Problem,
    List<string> Expected,
    string? Solution
);

/// <summary>
/// Đo độ đúng của "Chụp bài tập → gợi ý từng bước" (Đợt 6) trên Ollama thật: đáp án cuối (<c>answer</c>) phải chứa MỌI số của
/// <c>expected</c> (chuẩn hoá dấu phân cách hàng nghìn). Chạy riêng bằng <c>EVAL_ONLY=homework</c>.
/// </summary>
public static class HomeworkEval
{
    public static async Task<CaseResult> RunAsync(EvalHost host, HomeworkCase c, Action<string> log)
    {
        await using var scope = host.CreateScope();
        var generator = scope.ServiceProvider.GetRequiredService<HomeworkHintsGenerator>();
        var prompts = scope.ServiceProvider.GetRequiredService<IPromptLibrary>();
        var watch = Stopwatch.StartNew();
        var generated = await generator.GenerateAsync(c.Problem, CancellationToken.None);
        var answer = generated.IsSuccess ? generated.Value.Output.Answer : string.Empty;
        var answerChecked = generated.IsSuccess && generated.Value.AnswerChecked;
        var replaced = generated.IsSuccess && generated.Value.AnswerReplaced;
        var correct = generated.IsSuccess && c.Expected.All(n => Scoring.MentionsNumber(answer, n));
        var detail =
            $"correct={correct};checked={answerChecked};replaced={replaced};ms={watch.ElapsedMilliseconds}"
            + (generated.IsSuccess ? string.Empty : $";error={generated.Error.Code}")
            + (
                generated.IsSuccess && generated.Value.VerifyNote is { } note
                    ? ";verify=" + note.Replace(';', ',').Replace('=', '~')
                    : string.Empty
            );
        log($"{c.Id}: {detail}");
        return new CaseResult(
            c.Id,
            "homework",
            correct,
            c.Problem,
            answer,
            detail,
            null,
            $"{prompts.Get(PromptIds.HomeworkPlan).Label}+{prompts.Get(PromptIds.HomeworkVerify).Label}+{prompts.Get(PromptIds.HomeworkHints).Label}",
            []
        );
    }
}
