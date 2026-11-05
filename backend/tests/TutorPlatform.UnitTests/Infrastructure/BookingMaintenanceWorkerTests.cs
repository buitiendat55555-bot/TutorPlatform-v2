using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Bookings.Reminders;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Infrastructure.BackgroundJobs;

// NSubstitute cấu hình và kiểm tra lời gọi ISender.Send (trả ValueTask) bằng chính lời gọi đó — không phải tiêu thụ ValueTask.
#pragma warning disable CA2012

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>
/// Job nền bảo trì lịch đặt: chạy ngay khi khởi động rồi theo chu kỳ của <see cref="TimeProvider"/> (đồng hồ giả),
/// gửi hai command qua <see cref="ISender"/> trong scope riêng, lỗi không làm dừng worker, tắt bằng cấu hình.
/// </summary>
public sealed class BookingMaintenanceWorkerTests : IAsyncDisposable
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 11, 4, 1, 0, 0, TimeSpan.Zero)
    );
    private readonly ISender _sender = Substitute.For<ISender>();
    private ServiceProvider? _provider;
    private BookingMaintenanceWorker? _worker;

    public BookingMaintenanceWorkerTests()
    {
        _sender
            .Send(Arg.Any<SendSessionRemindersCommand>(), Arg.Any<CancellationToken>())
            .Returns(
                new ValueTask<SessionRemindersResult>(new SessionRemindersResult(0, 0, false))
            );
        _sender
            .Send(Arg.Any<ExpirePendingBookingsCommand>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<int>(0));
        _sender
            .Send(Arg.Any<ReleaseDuePayoutsCommand>(), Arg.Any<CancellationToken>())
            .Returns(new ValueTask<int>(0));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task StartAsync(bool enabled = true)
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => _sender);
        _provider = services.BuildServiceProvider();
        _worker = new BookingMaintenanceWorker(
            _provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(
                new ReminderOptions
                {
                    Enabled = enabled,
                    Interval = Interval,
                    LeadTime = TimeSpan.FromHours(24),
                    BatchSize = 50,
                }
            ),
            _time,
            NullLogger<BookingMaintenanceWorker>.Instance
        );
        await _worker.StartAsync(Ct);
    }

    private int ReminderCalls =>
        _sender.ReceivedCalls().Count(c => c.GetArguments()[0] is SendSessionRemindersCommand);

    private int ReleaseCalls =>
        _sender.ReceivedCalls().Count(c => c.GetArguments()[0] is ReleaseDuePayoutsCommand);

    private int ExpireCalls =>
        _sender.ReceivedCalls().Count(c => c.GetArguments()[0] is ExpirePendingBookingsCommand);

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("Worker không chạy như mong đợi.");
            }

            await Task.Delay(10, Ct);
        }
    }

    [Fact]
    public async Task Start_RunsOnceImmediately_ThenEveryInterval_WithConfiguredCommands()
    {
        await StartAsync();

        await WaitUntilAsync(() => ReminderCalls == 1 && ExpireCalls == 1 && ReleaseCalls == 1);
        _ = _sender
            .Received(1)
            .Send(
                Arg.Is<SendSessionRemindersCommand>(c =>
                    c.LeadTime == TimeSpan.FromHours(24) && c.BatchSize == 50
                ),
                Arg.Any<CancellationToken>()
            );

        _time.Advance(Interval);

        await WaitUntilAsync(() => ReminderCalls == 2 && ExpireCalls == 2 && ReleaseCalls == 2);
    }

    [Fact]
    public async Task StepThrows_OtherStepStillRuns_AndWorkerKeepsGoing()
    {
        _sender
            .Send(Arg.Any<SendSessionRemindersCommand>(), Arg.Any<CancellationToken>())
            .Throws(new InvalidOperationException("CSDL tạm lỗi"));
        await StartAsync();

        await WaitUntilAsync(() => ReminderCalls == 1 && ExpireCalls == 1 && ReleaseCalls == 1);

        _time.Advance(Interval);

        await WaitUntilAsync(() => ReminderCalls == 2 && ExpireCalls == 2 && ReleaseCalls == 2);
        _worker!.ExecuteTask!.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task Disabled_DoesNothing()
    {
        await StartAsync(enabled: false);

        await _worker!.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5), Ct);
        _time.Advance(Interval * 3);

        _sender.ReceivedCalls().ShouldBeEmpty();
    }

    public async ValueTask DisposeAsync()
    {
        if (_worker is not null)
        {
            await _worker.StopAsync(CancellationToken.None);
            _worker.Dispose();
        }

        if (_provider is not null)
        {
            await _provider.DisposeAsync();
        }
    }
}
