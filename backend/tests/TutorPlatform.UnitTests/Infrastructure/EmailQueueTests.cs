using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure;
using TutorPlatform.Infrastructure.Email;

namespace TutorPlatform.UnitTests.Infrastructure;

public class QueuedEmailSenderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static EmailMessage Message(int i = 0) =>
        new($"u{i}@example.com", null, $"Tiêu đề {i}", "<p>html</p>", "text");

    private static EmailOutbox Queue(int capacity = 1000) =>
        new(Options.Create(new EmailDispatchOptions { QueueCapacity = capacity }));

    [Fact]
    public async Task SendAsync_EnqueuesAndReturnsImmediately()
    {
        var queue = Queue();
        var sender = new QueuedEmailSender(queue);

        await sender.SendAsync(Message(1), Ct);

        queue.Reader.TryRead(out var queued).ShouldBeTrue();
        queued.ShouldBe(Message(1));
    }

    [Fact]
    public async Task SendAsync_WhenQueueFull_ThrowsWithoutBlocking()
    {
        var queue = Queue(capacity: 2);
        var sender = new QueuedEmailSender(queue);
        await sender.SendAsync(Message(1), Ct);
        await sender.SendAsync(Message(2), Ct);

        var full = sender.SendAsync(Message(3), Ct);

        // Không chờ chỗ trống (request không bị treo); handler bắt exception và chỉ log như lỗi SMTP trước đây.
        full.IsCompleted.ShouldBeTrue();
        await Should.ThrowAsync<InvalidOperationException>(full);
        queue.Reader.Count.ShouldBe(2);
    }
}

public class EmailDispatcherBackgroundServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static EmailMessage Message(int i) =>
        new($"u{i}@example.com", null, $"Tiêu đề {i}", "<p>html</p>", "text");

    private static (EmailOutbox Queue, EmailDispatcherBackgroundService Service) Create(
        IEmailTransport transport,
        int drainSeconds = 10,
        int maxAttempts = 1
    )
    {
        var options = Options.Create(
            new EmailDispatchOptions
            {
                QueueCapacity = 100,
                ShutdownDrainSeconds = drainSeconds,
                MaxAttempts = maxAttempts,
                RetryDelayMilliseconds = 1,
            }
        );
        var queue = new EmailOutbox(options);
        var service = new EmailDispatcherBackgroundService(
            queue,
            transport,
            options,
            NullLogger<EmailDispatcherBackgroundService>.Instance
        );
        return (queue, service);
    }

    [Fact]
    public async Task SendsQueuedMessages_InOrder()
    {
        var transport = new RecordingTransport();
        var (queue, service) = Create(transport);
        await service.StartAsync(Ct);

        queue.TryEnqueue(Message(1)).ShouldBeTrue();
        queue.TryEnqueue(Message(2)).ShouldBeTrue();
        await transport.WaitForAsync(2);
        await service.StopAsync(Ct);

        transport.Sent.Select(m => m.To).ShouldBe(["u1@example.com", "u2@example.com"]);
    }

    [Fact]
    public async Task SendFailure_IsLogged_AndServiceKeepsSending()
    {
        var transport = new RecordingTransport { FailFor = "u1@example.com" };
        var (queue, service) = Create(transport);
        await service.StartAsync(Ct);

        queue.TryEnqueue(Message(1));
        queue.TryEnqueue(Message(2));
        await transport.WaitForAsync(1);
        await service.StopAsync(Ct);

        transport.Attempts.ShouldBe(2);
        transport.Sent.Select(m => m.To).ShouldBe(["u2@example.com"]);
        service.ExecuteTask.ShouldNotBeNull().IsFaulted.ShouldBeFalse();
    }

    [Fact]
    public async Task TransientFailure_IsRetried_ThenDelivered()
    {
        var transport = new RecordingTransport { FailFirst = 2 };
        var (queue, service) = Create(transport, maxAttempts: 3);
        await service.StartAsync(Ct);

        queue.TryEnqueue(Message(1));
        await transport.WaitForAsync(1);
        await service.StopAsync(Ct);

        transport.Attempts.ShouldBe(3);
        transport.Sent.Select(m => m.To).ShouldBe(["u1@example.com"]);
    }

    [Fact]
    public async Task TransientFailure_GivesUpAfterMaxAttempts()
    {
        var transport = new RecordingTransport { FailFirst = 100 };
        var (queue, service) = Create(transport, maxAttempts: 3);
        await service.StartAsync(Ct);

        queue.TryEnqueue(Message(1));
        await transport.WaitForAttemptsAsync(3);
        await service.StopAsync(Ct);

        transport.Attempts.ShouldBe(3);
        transport.Sent.ShouldBeEmpty();
    }

    [Fact]
    public async Task AuthenticationFailure_IsPermanent_NotRetried()
    {
        var transport = new RecordingTransport
        {
            FailFirst = 100,
            Error = new MailKit.Security.AuthenticationException("bad credentials"),
        };
        var (queue, service) = Create(transport, maxAttempts: 3);
        await service.StartAsync(Ct);

        queue.TryEnqueue(Message(1));
        await transport.WaitForAttemptsAsync(1);
        await service.StopAsync(Ct);

        transport.Attempts.ShouldBe(1);
    }

    [Fact]
    public async Task Stop_DrainsRemainingMessages()
    {
        var transport = new RecordingTransport { Delay = TimeSpan.FromMilliseconds(30) };
        var (queue, service) = Create(transport);
        for (var i = 1; i <= 5; i++)
        {
            queue.TryEnqueue(Message(i));
        }

        await service.StartAsync(Ct);
        await transport.WaitForAttemptsAsync(1);
        await service.StopAsync(Ct);

        transport.Sent.Count.ShouldBe(5);
    }

    [Fact]
    public async Task Stop_WithHangingTransport_GivesUpAfterDrainTimeout()
    {
        var transport = new RecordingTransport { Hang = true };
        var (queue, service) = Create(transport, drainSeconds: 1);
        queue.TryEnqueue(Message(1));
        queue.TryEnqueue(Message(2));
        await service.StartAsync(Ct);
        await transport.WaitForAttemptsAsync(1);

        var watch = Stopwatch.StartNew();
        await service.StopAsync(Ct);
        watch.Stop();

        watch.Elapsed.ShouldBeLessThan(TimeSpan.FromSeconds(5));
        transport.Sent.ShouldBeEmpty();
    }

    [Fact]
    public void AddInfrastructure_RegistersQueuedSender_AndDispatcher()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:Default"] = "Host=unused" }
            )
            .Build();
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IEmailSender>().ShouldBeOfType<QueuedEmailSender>();
        provider.GetRequiredService<IEmailTransport>().ShouldBeOfType<SmtpEmailSender>();
        provider
            .GetServices<IHostedService>()
            .ShouldContain(s => s is EmailDispatcherBackgroundService);
    }

    private sealed class RecordingTransport : IEmailTransport
    {
        private readonly ConcurrentQueue<EmailMessage> _sent = new();
        private int _attempts;

        public string? FailFor { get; init; }

        /// <summary>Số lần thử đầu tiên bị lỗi (rồi thành công).</summary>
        public int FailFirst { get; init; }

        public Exception? Error { get; init; }

        public TimeSpan Delay { get; init; }

        public bool Hang { get; init; }

        public IReadOnlyList<EmailMessage> Sent => [.. _sent];

        public int Attempts => Volatile.Read(ref _attempts);

        public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _attempts);
            if (Hang)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancellationToken);
            }

            if (Attempts <= FailFirst)
            {
                throw Error ?? new InvalidOperationException("smtp down");
            }

            if (message.To == FailFor)
            {
                throw new InvalidOperationException("smtp down");
            }

            _sent.Enqueue(message);
        }

        public async Task WaitForAsync(int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (_sent.Count < count && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }
        }

        public async Task WaitForAttemptsAsync(int count)
        {
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (Attempts < count && DateTime.UtcNow < deadline)
            {
                await Task.Delay(10);
            }
        }
    }
}
