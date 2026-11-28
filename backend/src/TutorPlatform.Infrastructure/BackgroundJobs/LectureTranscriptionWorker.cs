using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.Infrastructure.BackgroundJobs;

/// <summary>
/// Chép lời giảng (Đợt 2): đọc tuần tự <see cref="ILectureChunkChannel"/>, mỗi khúc gửi
/// <see cref="TranscribeLectureChunkCommand"/> trong một scope DI riêng (Whisper chỉ chạy 1 luồng nên xử lý tuần tự là
/// đủ). Lỗi một khúc chỉ được log (không chứa nội dung lời giảng), worker không dừng.
/// </summary>
public sealed partial class LectureTranscriptionWorker(
    ILectureChunkChannel queue,
    IServiceScopeFactory scopeFactory,
    ILogger<LectureTranscriptionWorker> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var chunk in queue.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    var result = await sender.Send(
                        new TranscribeLectureChunkCommand(chunk),
                        stoppingToken
                    );
                    if (result.IsFailure)
                    {
                        LogChunkFailed(logger, chunk.SessionId, result.Error.Code);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    LogChunkCrashed(logger, chunk.SessionId, ex.GetType().Name);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Dừng ứng dụng: các khúc chưa chép bị bỏ (âm thanh không được lưu xuống đĩa).
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không chép được khúc lời giảng của buổi {SessionId}: {Code}"
    )]
    private static partial void LogChunkFailed(ILogger logger, Guid sessionId, string code);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Lỗi khi chép khúc lời giảng của buổi {SessionId}: {ExceptionType}"
    )]
    private static partial void LogChunkCrashed(
        ILogger logger,
        Guid sessionId,
        string exceptionType
    );
}
