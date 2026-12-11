using System.Net;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Homework;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Đọc đề bài từ ảnh qua <see cref="IChatClient"/> (ảnh gửi dạng <see cref="DataContent"/>). Với Ollama, yêu cầu được chuyển
/// sang model thị giác <c>AI:Vision:Model</c> bằng <see cref="ChatOptions.ModelId"/> (cùng máy Ollama, không thêm dịch vụ). Model
/// chưa được tải ⇒ 503 <c>ai.vision_unavailable</c>; mất kết nối ⇒ <c>ai.unavailable</c>; quá hạn ⇒ <c>ai.timeout</c>. Không log
/// nội dung ảnh hay chữ đọc được.
/// </summary>
public sealed partial class ChatImageTextReader(
    IChatClient chat,
    IAiAvailability availability,
    IPromptLibrary prompts,
    AiSettings settings,
    ILogger<ChatImageTextReader> logger
) : IImageTextReader
{
    public async Task<Result<string>> ReadAsync(
        ReadOnlyMemory<byte> image,
        string mediaType,
        CancellationToken cancellationToken
    )
    {
        var options = new ChatOptions
        {
            Temperature = 0,
            MaxOutputTokens = settings.Vision.MaxOutputTokens,
            ModelId = settings.Provider == AiProviderKind.Ollama ? settings.Vision.Model : null,
        };
        if (settings.Provider == AiProviderKind.Ollama)
        {
            // Đợt 10: dỡ model thị giác ngay sau khi đọc để model soạn gợi ý có trọn GPU (không chạy 2 model cùng lúc).
            options.AdditionalProperties = new()
            {
                [OllamaDefaultsChatClient.KeepAliveKey] = settings.Vision.KeepAlive,
            };
        }

        ChatMessage[] messages =
        [
            new(ChatRole.System, prompts.Get(PromptIds.HomeworkRead).Content),
            new(
                ChatRole.User,
                [new TextContent("Chép lại đề bài trong ảnh."), new DataContent(image, mediaType)]
            ),
        ];

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(settings.RequestTimeout);
        try
        {
            var response = await chat.GetResponseAsync(messages, options, deadline.Token);
            availability.ReportSuccess();
            return response.Text ?? string.Empty;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            LogTimedOut(logger);
            return AiErrors.Timeout;
        }
        catch (Exception ex) when (IsModelMissing(ex))
        {
            LogModelMissing(logger, settings.Vision.Model);
            return AiErrors.VisionUnavailable;
        }
        catch (Exception ex) when (AiFailure.IsConnectionFailure(ex))
        {
            availability.ReportConnectionFailure();
            LogConnectionLost(logger, ex.GetType().Name);
            return AiErrors.Unavailable;
        }
    }

    /// <summary>Ollama trả 404 "model ... not found" khi chưa <c>ollama pull</c> model thị giác.</summary>
    public static bool IsModelMissing(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (
                e is HttpRequestException { StatusCode: HttpStatusCode.NotFound }
                || (
                    e.Message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                    && e.Message.Contains("model", StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                return true;
            }
        }

        return false;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Đọc ảnh đề bài quá hạn.")]
    private static partial void LogTimedOut(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Chưa có model thị giác {Model} trên Ollama (chạy: ollama pull {Model})."
    )]
    private static partial void LogModelMissing(ILogger logger, string model);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Mất kết nối tới máy chạy mô hình khi đọc ảnh ({Exception})."
    )]
    private static partial void LogConnectionLost(ILogger logger, string exception);
}
