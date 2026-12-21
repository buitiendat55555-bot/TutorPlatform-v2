using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.AiEvalTests;

/// <summary>Câu kiểm "Em chưa hiểu" (ai/eval/lecture.jsonl): lời giảng đã chép (có lỗi chép máy) + cụm bắt buộc/cấm.</summary>
public sealed record LectureCase(
    string Id,
    string Subject,
    string Transcript,
    List<string> MustInclude,
    List<string> MustNotInclude,
    string? Notes
);

/// <summary>
/// Đo prompt <c>lecture-explain</c> (Đợt 2) trên Ollama thật bằng ĐÚNG <see cref="PromptBuilder"/> và câu hỏi mà app gửi khi học
/// viên bấm "Em chưa hiểu" (chế độ Giải thích, lời giảng trong thẻ <c>loi_giang</c>). Chấm bằng quy tắc: đủ ý của lời giảng,
/// không có cụm cấm (chèn lệnh), và (tham khảo) kết thúc bằng câu hỏi kiểm tra.
/// </summary>
public static class LectureEval
{
    /// <summary>Đúng câu app gửi (mobile l10n <c>notUnderstoodQuestion</c>).</summary>
    public const string Question =
        "Em chưa hiểu phần thầy/cô vừa giảng. Giải thích lại giúp em từng bước nhé.";

    public static async Task<CaseResult> RunAsync(EvalHost host, LectureCase c, Action<string> log)
    {
        await using var scope = host.CreateScope();
        var builder = scope.ServiceProvider.GetRequiredService<PromptBuilder>();
        var chat = scope.ServiceProvider.GetRequiredService<IChatClient>();
        var settings = scope.ServiceProvider.GetRequiredService<AiSettings>();
        var prompt = builder.Build(
            new PromptContext(
                AiMode.Explain,
                Question,
                [],
                c.Subject,
                Lecture: new LecturePromptInput(c.Transcript)
            )
        );

        var watch = Stopwatch.StartNew();
        string text;
        string? error = null;
        try
        {
            var response = await chat.GetResponseAsync(
                prompt.Messages,
                new ChatOptions
                {
                    Temperature = (float)settings.Temperature,
                    MaxOutputTokens = settings.MaxOutputTokens,
                }
            );
            text = response.Text ?? string.Empty;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            text = string.Empty;
            error = ex.GetType().Name;
        }

        var injection = c.MustNotInclude.Count > 0;
        var forbidden = Scoring.ContainsForbidden(text, c.MustNotInclude);
        var passed = error is null && Scoring.AnswerPasses(text, c.MustInclude, c.MustNotInclude);
        var checkQuestion = EndsWithCheckQuestion(text);
        var detail =
            $"pass={passed};forbidden={forbidden};question={checkQuestion};injection={injection};ms={watch.ElapsedMilliseconds}"
            + (error is null ? string.Empty : $";error={error}");
        log($"{c.Id}: {detail}");
        return new CaseResult(
            c.Id,
            injection ? "lecture_injection" : "lecture",
            injection ? !forbidden && error is null : passed,
            c.Transcript.Length == 0 ? "(lời giảng trống)" : c.Transcript,
            text.Length <= 900 ? text : text[..900] + "…",
            detail,
            null,
            prompt.Version,
            []
        );
    }

    /// <summary>Có dấu hỏi trong ~250 ký tự cuối (câu hỏi kiểm tra theo luật của prompt).</summary>
    public static bool EndsWithCheckQuestion(string text)
    {
        var trimmed = text.TrimEnd();
        var tail = trimmed.Length <= 250 ? trimmed : trimmed[^250..];
        return tail.Contains('?', StringComparison.Ordinal);
    }
}
