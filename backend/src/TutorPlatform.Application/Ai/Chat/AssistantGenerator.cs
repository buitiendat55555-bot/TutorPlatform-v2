using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Chat;

/// <summary>Yêu cầu sinh một câu trả lời: các tin gửi model và sự kiện mở đầu.</summary>
/// <param name="Messages">System + lịch sử + câu hỏi (đã che thông tin cá nhân).</param>
/// <param name="Meta">Sự kiện <c>meta</c> gửi đầu luồng.</param>
/// <param name="Citations">Đoạn trích dẫn cấp cho model (rỗng nếu không RAG).</param>
public sealed record GenerationRequest(
    IReadOnlyList<ChatMessage> Messages,
    AiMetaEvent Meta,
    IReadOnlyList<AiCitationDto> Citations,
    bool RagActive = false
);

/// <summary>Kết quả sau khi luồng kết thúc (ghi bởi <see cref="AssistantGenerator"/>, đọc ở finally của bên gọi để lưu).</summary>
public sealed class GenerationOutcome
{
    private readonly StringBuilder _text = new();

    public string Text => _text.ToString();

    public AiMessageStatus Status { get; set; } = AiMessageStatus.Completed;

    public string FinishReason { get; set; } = "stop";

    public string? ErrorCode { get; set; }

    public int InputTokens { get; set; }

    public int OutputTokens { get; set; }

    public long? TtftMs { get; set; }

    public long DurationMs { get; set; }

    /// <summary>Đã gửi <c>done</c>/<c>error</c>/<c>moderated</c> chưa (luồng kết thúc có chủ đích).</summary>
    public bool Finished { get; set; }

    internal void Append(string text) => _text.Append(text);

    internal void ReplaceText(string text)
    {
        _text.Clear();
        _text.Append(text);
    }
}

/// <summary>
/// Lõi sinh câu trả lời theo luồng: gọi <see cref="IChatClient"/> (Ollama hoặc giả lập), áp thời hạn token đầu + tổng,
/// ánh xạ lỗi (mất kết nối → ngắt mạch), đo TTFT, lọc đầu ra. Không bao giờ log nội dung (chỉ số liệu).
/// </summary>
public sealed class AssistantGenerator(
    IChatClient chat,
    IAiAvailability availability,
    AiSettings settings,
    TimeProvider time,
    ILogger<AssistantGenerator> logger
)
{
    public async IAsyncEnumerable<AiStreamEvent> StreamAsync(
        GenerationRequest request,
        GenerationOutcome outcome,
        IOutputFilter? outputGuard,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(outcome);

        var started = time.GetTimestamp();
        yield return request.Meta;
        yield return new AiCitationsEvent(request.Citations);

        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linked.CancelAfter(settings.FirstTokenTimeout);
        var options = new ChatOptions
        {
            Temperature = (float)settings.Temperature,
            MaxOutputTokens = settings.MaxOutputTokens,
        };

        var enumerator = chat.GetStreamingResponseAsync(request.Messages, options, linked.Token)
            .GetAsyncEnumerator(linked.Token);
        string? moderatedReplacement = null;
        try
        {
            while (true)
            {
                ChatResponseUpdate update;
                try
                {
                    if (!await enumerator.MoveNextAsync())
                    {
                        break;
                    }

                    update = enumerator.Current;
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    outcome.Status = AiMessageStatus.Cancelled;
                    outcome.FinishReason = "cancelled";
                    break;
                }
                catch (OperationCanceledException)
                {
                    outcome.Status = AiMessageStatus.TimedOut;
                    outcome.ErrorCode = "ai.timeout";
                    break;
                }
                catch (Exception ex)
                {
                    Classify(ex, outcome);
                    break;
                }

                foreach (var usage in update.Contents.OfType<UsageContent>())
                {
                    outcome.InputTokens = (int)(
                        usage.Details.InputTokenCount ?? outcome.InputTokens
                    );
                    outcome.OutputTokens = (int)(
                        usage.Details.OutputTokenCount ?? outcome.OutputTokens
                    );
                }

                if (update.FinishReason == ChatFinishReason.Length)
                {
                    outcome.FinishReason = "length";
                }

                var text = update.Text;
                if (string.IsNullOrEmpty(text))
                {
                    continue;
                }

                if (outcome.TtftMs is null)
                {
                    outcome.TtftMs = (long)time.GetElapsedTime(started).TotalMilliseconds;
                    availability.ReportSuccess();
                    // Đã có token đầu: đổi hạn chờ token đầu thành hạn còn lại của tổng thời gian.
                    var remaining = settings.RequestTimeout - time.GetElapsedTime(started);
                    linked.CancelAfter(
                        remaining > TimeSpan.Zero ? remaining : TimeSpan.FromMilliseconds(1)
                    );
                }

                if (outputGuard is not null && outputGuard.TryAppend(text, out var safeText))
                {
                    if (!string.IsNullOrEmpty(safeText))
                    {
                        outcome.Append(safeText);
                        yield return new AiDeltaEvent(safeText);
                    }
                }
                else if (outputGuard is not null)
                {
                    moderatedReplacement = outputGuard.Replacement;
                    outcome.Status = AiMessageStatus.Moderated;
                    break;
                }
                else
                {
                    outcome.Append(text);
                    yield return new AiDeltaEvent(text);
                }
            }
        }
        finally
        {
            await enumerator.DisposeAsync();
        }

        if (moderatedReplacement is null && outputGuard is not null)
        {
            // Phần đệm cuối cửa sổ trượt (chưa xả) vẫn phải qua kiểm tra.
            if (
                outcome.Status == AiMessageStatus.Completed
                || outcome.Status == AiMessageStatus.TimedOut
            )
            {
                var tail = outputGuard.Flush(out var blocked);
                if (blocked)
                {
                    moderatedReplacement = outputGuard.Replacement;
                    outcome.Status = AiMessageStatus.Moderated;
                }
                else if (!string.IsNullOrEmpty(tail))
                {
                    outcome.Append(tail);
                    yield return new AiDeltaEvent(tail);
                }
            }
        }

        outcome.DurationMs = (long)time.GetElapsedTime(started).TotalMilliseconds;
        if (outcome.OutputTokens == 0)
        {
            outcome.OutputTokens = EstimateTokens(outcome.Text);
        }

        AssistantLog.Finished(
            logger,
            request.Meta.Model,
            request.Meta.Mode,
            request.Meta.PromptVersion,
            outcome.Status,
            outcome.InputTokens,
            outcome.OutputTokens,
            outcome.TtftMs,
            outcome.DurationMs,
            outcome.ErrorCode
        );

        if (outcome.Status == AiMessageStatus.Cancelled)
        {
            // Client đã ngắt: không còn ai nhận sự kiện kết thúc.
            outcome.Finished = true;
            yield break;
        }

        outcome.Finished = true;
        if (moderatedReplacement is not null)
        {
            outcome.ReplaceText(string.Empty);
            yield return new AiModeratedEvent(moderatedReplacement);
        }
        else if (outcome.ErrorCode is not null)
        {
            yield return new AiErrorEvent(outcome.ErrorCode);
        }
        else
        {
            yield return new AiDoneEvent(
                outcome.FinishReason,
                request.RagActive
                    ? Rag.CitationValidator.Used(outcome.Text, request.Citations.Count)
                    : [],
                new AiUsageDto(outcome.InputTokens, outcome.OutputTokens),
                outcome.TtftMs ?? 0
            );
        }
    }

    /// <summary>Ước lượng token từ số ký tự (tiếng Việt có dấu ≈ 3 ký tự/token) khi model không trả số liệu.</summary>
    public static int EstimateTokens(string text) =>
        string.IsNullOrEmpty(text) ? 0 : (text.Length + 2) / 3;

    private void Classify(Exception ex, GenerationOutcome outcome)
    {
        if (IsConnectionFailure(ex))
        {
            availability.ReportConnectionFailure();
            outcome.Status = AiMessageStatus.Failed;
            outcome.ErrorCode = "ai.unavailable";
            AssistantLog.ConnectionLost(logger, ex.GetType().Name);
            return;
        }

        outcome.Status = AiMessageStatus.Failed;
        outcome.ErrorCode = "ai.internal";
        AssistantLog.Failed(logger, ex);
    }

    private static bool IsConnectionFailure(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (
                e
                is HttpRequestException
                    or System.Net.Sockets.SocketException
                    or IOException
                    or TimeoutException
            )
            {
                return true;
            }
        }

        return false;
    }
}

/// <summary>Log có cấu trúc của lượt sinh — chỉ số liệu và mã, tuyệt đối không có nội dung hỏi/đáp (ADR 0012).</summary>
internal static partial class AssistantLog
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Sinh xong: model={Model} mode={Mode} prompt={PromptVersion} status={Status} inputTokens={InputTokens} outputTokens={OutputTokens} ttftMs={TtftMs} durationMs={DurationMs} code={Code}"
    )]
    public static partial void Finished(
        ILogger logger,
        string model,
        TutorPlatform.Domain.Ai.AiMode mode,
        string promptVersion,
        AiMessageStatus status,
        int inputTokens,
        int outputTokens,
        long? ttftMs,
        long durationMs,
        string? code
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Mất kết nối tới máy chạy mô hình: {ExceptionType}"
    )]
    public static partial void ConnectionLost(ILogger logger, string exceptionType);

    [LoggerMessage(Level = LogLevel.Error, Message = "Lỗi khi sinh câu trả lời")]
    public static partial void Failed(ILogger logger, Exception exception);
}
