using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Coupons;

namespace TutorPlatform.UnitTests.Application.Coupons;

/// <summary>Giới hạn thử mã khi đặt lịch (chống dò mã): cửa sổ trượt theo từng học viên.</summary>
public class CouponAttemptLimiterTests
{
    private static readonly DateTimeOffset Start = new(2026, 11, 23, 3, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Start);

    private CouponAttemptLimiter NewLimiter() => new(_time);

    [Fact]
    public void Limit_IsTenPerMinute_ContractValues()
    {
        CouponAttemptLimiter.PermitLimit.ShouldBe(10);
        CouponAttemptLimiter.Window.ShouldBe(TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void EleventhAttemptInWindow_IsRejected_AndRejectionDoesNotConsumePermit()
    {
        var limiter = NewLimiter();
        var user = Guid.CreateVersion7();

        for (var i = 0; i < CouponAttemptLimiter.PermitLimit; i++)
        {
            limiter.TryAcquire(user).ShouldBeTrue($"lần {i + 1}");
        }

        limiter.TryAcquire(user).ShouldBeFalse();
        limiter.TryAcquire(user).ShouldBeFalse();

        // Các lần bị từ chối không được ghi nhận: sau đúng một cửa sổ kể từ lần đầu là dùng lại được ngay.
        _time.Advance(CouponAttemptLimiter.Window);
        limiter.TryAcquire(user).ShouldBeTrue();
    }

    [Fact]
    public void Users_AreIndependent()
    {
        var limiter = NewLimiter();
        var a = Guid.CreateVersion7();
        var b = Guid.CreateVersion7();
        for (var i = 0; i < CouponAttemptLimiter.PermitLimit; i++)
        {
            limiter.TryAcquire(a).ShouldBeTrue();
        }

        limiter.TryAcquire(a).ShouldBeFalse();
        limiter.TryAcquire(b).ShouldBeTrue();
    }

    [Fact]
    public void Window_Slides_OldAttemptsExpireOneByOne()
    {
        var limiter = NewLimiter();
        var user = Guid.CreateVersion7();

        // 5 lần ở t=0, 5 lần ở t=30s ⇒ đầy.
        for (var i = 0; i < 5; i++)
        {
            limiter.TryAcquire(user).ShouldBeTrue();
        }

        _time.Advance(TimeSpan.FromSeconds(30));
        for (var i = 0; i < 5; i++)
        {
            limiter.TryAcquire(user).ShouldBeTrue();
        }

        limiter.TryAcquire(user).ShouldBeFalse();

        // t=59s: chưa lần nào hết hạn. t=60s: 5 lần đầu rơi khỏi cửa sổ (biên: <= windowStart) ⇒ được thêm đúng 5.
        _time.Advance(TimeSpan.FromSeconds(29));
        limiter.TryAcquire(user).ShouldBeFalse();
        _time.Advance(TimeSpan.FromSeconds(1));
        for (var i = 0; i < 5; i++)
        {
            limiter.TryAcquire(user).ShouldBeTrue($"lần {i + 1} sau khi trượt");
        }

        limiter.TryAcquire(user).ShouldBeFalse();
    }
}
