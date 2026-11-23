using System.ComponentModel.DataAnnotations;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Email;

/// <summary>Cấu hình hàng đợi gửi mail (mục <c>Email:Dispatch</c>).</summary>
public sealed class EmailDispatchOptions
{
    public const string SectionName = "Email:Dispatch";

    /// <summary>Số mail tối đa chờ gửi; đầy thì mail mới bị từ chối (không chặn request).</summary>
    [Range(1, 100_000)]
    public int QueueCapacity { get; set; } = 1000;

    /// <summary>Khi tắt ứng dụng: thời gian tối đa để gửi nốt mail còn trong hàng đợi.</summary>
    [Range(1, 120)]
    public int ShutdownDrainSeconds { get; set; } = 10;

    /// <summary>Số lần thử gửi tối đa mỗi mail khi lỗi tạm thời (mạng, SMTP 4xx); lỗi vĩnh viễn (xác thực, 5xx) không thử lại.</summary>
    [Range(1, 10)]
    public int MaxAttempts { get; set; } = 3;

    /// <summary>Chờ trước lần thử lại đầu tiên (mili giây), nhân đôi mỗi lần sau.</summary>
    [Range(0, 60_000)]
    public int RetryDelayMilliseconds { get; set; } = 2000;
}

/// <summary>Kênh gửi mail thật (SMTP) mà dispatcher nền dùng; tách khỏi <see cref="IEmailSender"/> của Application.</summary>
public interface IEmailTransport
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <summary>Hàng đợi mail trong bộ nhớ (<see cref="Channel{T}"/> có giới hạn), dùng chung giữa sender và dispatcher.</summary>
public sealed class EmailOutbox
{
    private readonly Channel<EmailMessage> _channel;

    public EmailOutbox(IOptions<EmailDispatchOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _channel = Channel.CreateBounded<EmailMessage>(
            new BoundedChannelOptions(options.Value.QueueCapacity)
            {
                // Wait + TryWrite: đầy thì TryWrite trả false ngay (không chờ), không âm thầm bỏ mail.
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
            }
        );
    }

    public ChannelReader<EmailMessage> Reader => _channel.Reader;

    public bool TryEnqueue(EmailMessage message) => _channel.Writer.TryWrite(message);
}

/// <summary>
/// <see cref="IEmailSender"/> production: chỉ xếp mail vào <see cref="EmailOutbox"/> rồi trả về ngay. Request không chờ
/// SMTP → không treo khi SMTP chết và thời gian phản hồi không phụ thuộc email có tồn tại hay không.
/// Hàng đợi đầy → <see cref="InvalidOperationException"/> (handler bắt và log như lỗi gửi).
/// </summary>
public sealed class QueuedEmailSender(EmailOutbox queue) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        return queue.TryEnqueue(message)
            ? Task.CompletedTask
            : Task.FromException(new InvalidOperationException("Hàng đợi email đã đầy."));
    }
}

/// <summary>
/// Dịch vụ nền đọc <see cref="EmailOutbox"/> và gửi qua <see cref="IEmailTransport"/>. Lỗi gửi chỉ ghi log (không ghi
/// nội dung/link/token), không làm dừng dịch vụ. Khi tắt: gửi nốt mail còn lại trong tối đa
/// <see cref="EmailDispatchOptions.ShutdownDrainSeconds"/> giây.
/// </summary>
public sealed partial class EmailDispatcherBackgroundService(
    EmailOutbox queue,
    IEmailTransport transport,
    IOptions<EmailDispatchOptions> options,
    ILogger<EmailDispatcherBackgroundService> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Lần gửi đang dở khi bắt đầu tắt vẫn được chạy tiếp, chỉ bị huỷ khi hết hạn xả hàng đợi.
        using var hardStop = new CancellationTokenSource();
        var drain = TimeSpan.FromSeconds(options.Value.ShutdownDrainSeconds);
        await using var registration = stoppingToken.Register(() => hardStop.CancelAfter(drain));

        try
        {
            await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
            {
                await SendSafelyAsync(message, hardStop.Token);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Đang tắt: chuyển sang xả hàng đợi.
        }

        while (!hardStop.IsCancellationRequested && queue.Reader.TryRead(out var message))
        {
            await SendSafelyAsync(message, hardStop.Token);
        }

        if (queue.Reader.Count > 0)
        {
            LogDroppedOnShutdown(logger, queue.Reader.Count);
        }
    }

    private async Task SendSafelyAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var maxAttempts = Math.Max(1, options.Value.MaxAttempts);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await transport.SendAsync(message, cancellationToken);
                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                LogSendCancelled(logger);
                return;
            }
            catch (Exception ex)
            {
                // Chỉ loại lỗi + tiêu đề (cố định theo mẫu); không ghi người nhận, nội dung, link hay token.
                if (attempt >= maxAttempts || IsPermanent(ex))
                {
                    LogSendFailed(logger, ex.GetType().Name, message.Subject);
                    return;
                }

                LogRetrying(logger, ex.GetType().Name, message.Subject, attempt, maxAttempts);
                var delay = TimeSpan.FromMilliseconds(
                    options.Value.RetryDelayMilliseconds * Math.Pow(2, attempt - 1)
                );
                try
                {
                    await Task.Delay(delay, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    LogSendCancelled(logger);
                    return;
                }
            }
        }
    }

    /// <summary>Lỗi không đáng thử lại: sai thông tin đăng nhập hoặc máy chủ từ chối vĩnh viễn (SMTP 5xx).</summary>
    private static bool IsPermanent(Exception ex) =>
        ex is MailKit.Security.AuthenticationException
        || (ex is MailKit.Net.Smtp.SmtpCommandException smtp && (int)smtp.StatusCode >= 500);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Gửi email \"{Subject}\" lỗi ({ErrorType}), thử lại sau lần {Attempt}/{MaxAttempts}"
    )]
    private static partial void LogRetrying(
        ILogger logger,
        string errorType,
        string subject,
        int attempt,
        int maxAttempts
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Không gửi được email \"{Subject}\": {ErrorType}"
    )]
    private static partial void LogSendFailed(ILogger logger, string errorType, string subject);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Huỷ gửi email do hết thời gian khi tắt")]
    private static partial void LogSendCancelled(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Tắt ứng dụng khi còn {Count} email chưa gửi trong hàng đợi"
    )]
    private static partial void LogDroppedOnShutdown(ILogger logger, int count);
}
