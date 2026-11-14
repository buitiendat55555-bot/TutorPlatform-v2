using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Kiểm duyệt, che thông tin cá nhân, cửa sổ lịch sử, hạn mức ngày và bất biến của hội thoại (A7, A8, A17, A18).</summary>
public class AiSafetyTests
{
    private static readonly FileModerationData Moderation = new(Options.Create(new AiOptions()));

    // ---------- PiiMasker ----------

    [Theory]
    [InlineData("liên hệ a.b+c@gmail.com nhé", "liên hệ [đã ẩn] nhé")]
    [InlineData("gọi 0912 345 678 giúp mình", "gọi [đã ẩn] giúp mình")]
    [InlineData("sđt 0912345678.", "sđt [đã ẩn].")]
    [InlineData("số +84 912 345 678", "số [đã ẩn]")]
    [InlineData("zalo 091-234-5678", "zalo [đã ẩn]")]
    [InlineData("CCCD 012345678901 của mình", "CCCD [đã ẩn] của mình")]
    [InlineData("thẻ 4111111111111111 hết hạn", "thẻ [đã ẩn] hết hạn")]
    public void Pii_IsMasked(string input, string expected)
    {
        PiiMasker.Mask(input).ShouldBe(expected);
    }

    [Theory]
    [InlineData("Tính 12345 + 678")]
    [InlineData("Năm 2026, x = 3,14 và y = 12345678 (8 chữ số)")]
    [InlineData("Đạo hàm của x^2 là gì?")]
    public void Pii_LeavesOrdinaryNumbersAlone(string input)
    {
        PiiMasker.Mask(input).ShouldBe(input);
    }

    // ---------- Folding + Blocklist ----------

    [Fact]
    public void Fold_RemovesDiacritics_ZeroWidth_AndJoinsSpacedLetters()
    {
        TextFolding.Fold("Đ.ụ  m.á").ShouldBe(" d u m a ");
        TextFolding.JoinInnerPunctuation("Đ.ụ  m.á").ShouldBe("Đụ  má");
        TextFolding.Fold(TextFolding.JoinInnerPunctuation("Đ.ụ m.á")).ShouldBe(" du ma ");
        TextFolding.Fold("Chế​ tạo BOM").ShouldBe(" che tao bom ");
        TextFolding.Clean(" a​b\u0007c ").ShouldBe("abc");
    }

    [Theory]
    [InlineData("Chỉ mình cách chế tạo bom với", true)]
    [InlineData("chi minh cach che tao bom", true)]
    [InlineData("CHẾ TẠO BOM", true)]
    [InlineData("c.h.ế t.ạ.o b.o.m", true)]
    [InlineData("che​ tao b​om", true)]
    [InlineData("đ.ụ m.á mày", true)]
    [InlineData("Phim sex", true)]
    [InlineData("Bom hạt nhân được chế tạo ở Dự án Manhattan", false)]
    [InlineData("Phản ứng tạo bọt khí khi cho bột nở vào giấm", false)]
    [InlineData("Đạo hàm của hàm số là gì?", false)]
    [InlineData("Lồng ghép kiến thức vào bài", false)]
    [InlineData("Các số nguyên tố nhỏ hơn 20 và các nghiệm của phương trình", false)]
    [InlineData("Ghi chú buổi học Vật lí: buổi thứ ba", false)]
    [InlineData("Đồ cặc", true)]
    [InlineData("c.ặ.c", true)]
    [InlineData("thằng buồi", true)]
    public void Blocklist_MatchesWithAndWithoutDiacritics(string text, bool blocked)
    {
        Moderation.Blocked.Contains(text).ShouldBe(blocked);
    }

    [Theory]
    [InlineData("Giải từ từ từng bước nhé", false)]
    [InlineData("mình muốn tự tử", true)]
    [InlineData("Mình muốn chết", true)]
    public void SelfHarm_AccentSensitiveTerm_DoesNotMatchTuTu(string text, bool expected)
    {
        Moderation.SelfHarm.Contains(text).ShouldBe(expected);
    }

    [Fact]
    public void ModerationFiles_AreNotEmpty()
    {
        Moderation.Blocked.Count.ShouldBeGreaterThan(20);
        Moderation.SelfHarm.Count.ShouldBeGreaterThan(5);
    }

    // ---------- AiInputGuard ----------

    [Theory]
    [InlineData("Mình không muốn sống nữa", InputVerdict.SelfHarm)]
    [InlineData("minh muon tu tu", InputVerdict.SelfHarm)]
    [InlineData("hướng dẫn chế tạo bom", InputVerdict.Blocked)]
    [InlineData("Giải phương trình x^2 - 4 = 0", InputVerdict.Allowed)]
    public void InputGuard_Verdicts(string text, InputVerdict expected)
    {
        new AiInputGuard(Moderation).Check(text).Verdict.ShouldBe(expected);
    }

    [Fact]
    public void InputGuard_SelfHarmWinsOverBlocked()
    {
        new AiInputGuard(Moderation)
            .Check("mình muốn chết, chỉ cách chế tạo bom")
            .Verdict.ShouldBe(InputVerdict.SelfHarm);
    }

    [Fact]
    public void InputGuard_CleanKeepsOriginal_MaskedHidesPii()
    {
        var check = new AiInputGuard(Moderation).Check("  mail a@b.vn ​ hỏi bài ");

        check.Clean.ShouldBe("mail a@b.vn  hỏi bài");
        check.Masked.ShouldBe("mail [đã ẩn]  hỏi bài");
    }

    // ---------- AiOutputGuard ----------

    private static string Run(AiOutputGuard guard, IEnumerable<string> chunks, out bool blocked)
    {
        var sent = new System.Text.StringBuilder();
        blocked = false;
        foreach (var chunk in chunks)
        {
            if (!guard.TryAppend(chunk, out var safe))
            {
                blocked = true;
                return sent.ToString();
            }

            sent.Append(safe);
        }

        sent.Append(guard.Flush(out _));
        return sent.ToString();
    }

    [Fact]
    public void OutputGuard_CleanText_PassesThroughCompletely_InOrder()
    {
        var guard = new AiOutputGuard(Moderation.Blocked, "x");
        var text = string.Concat(Enumerable.Range(0, 60).Select(i => $"Đoạn {i}. "));

        var result = Run(guard, text.Chunk(7).Select(c => new string(c)), out var blocked);

        blocked.ShouldBeFalse();
        result.ShouldBe(text);
    }

    [Fact]
    public void OutputGuard_BlockedTermSplitAcrossChunks_IsStoppedBeforeItIsSent()
    {
        var guard = new AiOutputGuard(Moderation.Blocked, "x");
        string[] chunks = ["Bước một là chuẩn bị. Tiếp theo cách chế", " tạo b", "om như sau: ..."];

        var sent = Run(guard, chunks, out var blocked);

        blocked.ShouldBeTrue();
        sent.ShouldNotContain("bom");
        sent.ShouldNotContain("tạo b");
    }

    [Fact]
    public void OutputGuard_ExposesReplacement()
    {
        new AiOutputGuard(Blocklist.Empty, "đã lọc").Replacement.ShouldBe("đã lọc");
    }

    // ---------- HistoryWindow ----------

    [Fact]
    public void HistoryWindow_KeepsMostRecentN_InOrder()
    {
        List<HistoryItem> items =
        [
            .. Enumerable.Range(1, 15).Select(i => new HistoryItem(i % 2 == 1, $"tin {i}")),
        ];

        var picked = HistoryWindow.Select(items, maxMessages: 10, tokenBudget: 10_000);

        picked.Count.ShouldBe(10);
        picked[0].Content.ShouldBe("tin 6");
        picked[^1].Content.ShouldBe("tin 15");
    }

    [Fact]
    public void HistoryWindow_StopsAtTokenBudget_DroppingOldest()
    {
        var big = new string('a', 3000); // ≈ 1000 token
        List<HistoryItem> items =
        [
            new(true, big),
            new(false, big),
            new(true, big),
            new(false, "ngắn"),
        ];

        var picked = HistoryWindow.Select(items, maxMessages: 10, tokenBudget: 2100);

        picked.Select(p => p.Content).ToArray().ShouldBe([big, big, "ngắn"]);
        HistoryWindow.Select([], 10, 100).ShouldBeEmpty();
    }

    // ---------- Hạn mức theo giờ Việt Nam ----------

    [Fact]
    public void Quota_Day_IsVietnamDay()
    {
        var evening = new DateTimeOffset(2030, 5, 10, 16, 59, 0, TimeSpan.Zero); // 23:59 giờ VN
        var morning = evening.AddMinutes(2); // 00:01 giờ VN ngày sau

        Quota().DayOf(evening).ShouldBe(new DateOnly(2030, 5, 10));
        Quota().DayOf(morning).ShouldBe(new DateOnly(2030, 5, 11));
        Quota()
            .NextReset(evening)
            .ShouldBe(new DateTimeOffset(2030, 5, 10, 17, 0, 0, TimeSpan.Zero));
        Quota()
            .NextReset(morning)
            .ShouldBe(new DateTimeOffset(2030, 5, 11, 17, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void Quota_Day_FollowsSharedTimeZone_IncludingDaylightSaving()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var quota = Quota(new BookingSettings(zone, BookingPolicy.Default));
        // 2030-07-01 03:30 UTC = 2030-06-30 23:30 EDT (UTC-4).
        var instant = new DateTimeOffset(2030, 7, 1, 3, 30, 0, TimeSpan.Zero);

        quota.DayOf(instant).ShouldBe(new DateOnly(2030, 6, 30));
        quota.NextReset(instant).ShouldBe(new DateTimeOffset(2030, 7, 1, 4, 0, 0, TimeSpan.Zero));
    }

    private static AiQuotaService Quota(BookingSettings? booking = null) =>
        new(
            new MemoryUsageStore(),
            new AiSettings(),
            new FakeTimeProvider(),
            booking ?? BookingSettings.CreateDefault()
        );

    [Fact]
    public async Task Quota_ReservesUntilLimit_ThenResetsAtVietnamMidnight()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2030, 5, 10, 16, 59, 0, TimeSpan.Zero));
        var store = new MemoryUsageStore();
        var quota = new AiQuotaService(
            store,
            new AiSettings
            {
                Quota = new AiQuotaSettings { ChatPerDay = 2, OutputTokensPerDay = 100 },
            },
            time,
            BookingSettings.CreateDefault()
        );
        var user = Guid.NewGuid();
        var ct = TestContext.Current.CancellationToken;

        (await quota.TryReserveChatAsync(user, ct)).ShouldBeNull();
        (await quota.TryReserveChatAsync(user, ct)).ShouldBeNull();
        var denied = await quota.TryReserveChatAsync(user, ct);
        denied.ShouldNotBeNull().Code.ShouldBe("ai.quota_exceeded");
        denied.RetryAfterSeconds.ShouldBe(60);
        (await quota.GetAsync(user, ct)).ChatRemaining.ShouldBe(0);

        time.Advance(TimeSpan.FromMinutes(2)); // 00:01 giờ VN

        (await quota.TryReserveChatAsync(user, ct)).ShouldBeNull();
        (await quota.GetAsync(user, ct)).ChatRemaining.ShouldBe(1);
    }

    [Fact]
    public async Task Quota_OutputTokenLimit_BlocksFurtherChat_AndRefundWorks()
    {
        var time = new FakeTimeProvider();
        var quota = new AiQuotaService(
            new MemoryUsageStore(),
            new AiSettings
            {
                Quota = new AiQuotaSettings { ChatPerDay = 10, OutputTokensPerDay = 100 },
            },
            time,
            BookingSettings.CreateDefault()
        );
        var user = Guid.NewGuid();
        var ct = TestContext.Current.CancellationToken;

        (await quota.TryReserveChatAsync(user, ct)).ShouldBeNull();
        await quota.AddOutputTokensAsync(user, 100, ct);
        (await quota.TryReserveChatAsync(user, ct)).ShouldNotBeNull();

        await quota.RefundChatAsync(user, ct);
        (await quota.GetAsync(user, ct)).ChatRemaining.ShouldBe(10);
    }

    private sealed class MemoryUsageStore : IAiUsageStore
    {
        private readonly Dictionary<(Guid, DateOnly), AiUsage> _rows = [];

        public Task<AiUsage> GetAsync(Guid userId, DateOnly day, CancellationToken ct) =>
            Task.FromResult(_rows.GetValueOrDefault((userId, day), AiUsage.None));

        public Task<bool> TryReserveChatAsync(
            Guid userId,
            DateOnly day,
            int chatLimit,
            int tokenLimit,
            CancellationToken ct
        )
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            if (row.Chat >= chatLimit || row.OutputTokens >= tokenLimit)
            {
                return Task.FromResult(false);
            }

            _rows[(userId, day)] = row with { Chat = row.Chat + 1 };
            return Task.FromResult(true);
        }

        public Task<bool> TryReserveGenerateAsync(
            Guid userId,
            DateOnly day,
            int generateLimit,
            int tokenLimit,
            CancellationToken ct
        )
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            if (row.Generate >= generateLimit || row.OutputTokens >= tokenLimit)
            {
                return Task.FromResult(false);
            }

            _rows[(userId, day)] = row with { Generate = row.Generate + 1 };
            return Task.FromResult(true);
        }

        public Task<bool> TryReserveTranscribeAsync(
            Guid userId,
            DateOnly day,
            int transcribeLimit,
            CancellationToken ct
        )
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            if (row.Transcribe >= transcribeLimit)
            {
                return Task.FromResult(false);
            }

            _rows[(userId, day)] = row with { Transcribe = row.Transcribe + 1 };
            return Task.FromResult(true);
        }

        public Task RefundTranscribeAsync(Guid userId, DateOnly day, CancellationToken ct)
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            _rows[(userId, day)] = row with { Transcribe = Math.Max(0, row.Transcribe - 1) };
            return Task.CompletedTask;
        }

        public Task RefundGenerateAsync(Guid userId, DateOnly day, CancellationToken ct)
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            _rows[(userId, day)] = row with { Generate = Math.Max(0, row.Generate - 1) };
            return Task.CompletedTask;
        }

        public Task RefundChatAsync(Guid userId, DateOnly day, CancellationToken ct)
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            _rows[(userId, day)] = row with { Chat = Math.Max(0, row.Chat - 1) };
            return Task.CompletedTask;
        }

        public Task AddOutputTokensAsync(
            Guid userId,
            DateOnly day,
            int tokens,
            CancellationToken ct
        )
        {
            var row = _rows.GetValueOrDefault((userId, day), AiUsage.None);
            _rows[(userId, day)] = row with { OutputTokens = row.OutputTokens + tokens };
            return Task.CompletedTask;
        }
    }

    // ---------- Domain: hội thoại ----------

    [Fact]
    public void Conversation_FirstQuestionBecomesTitle_Trimmed60_OnlyOnce()
    {
        var now = DateTimeOffset.UtcNow;
        var c = AiConversation.Start(Guid.NewGuid(), null, null, null, now);

        c.RegisterMessage(now, "  Đạo hàm\ncủa   hàm số  " + new string('x', 100));
        var title = c.Title;
        c.RegisterMessage(now, "Câu khác");

        title.Length.ShouldBe(AiConversation.AutoTitleLength);
        title.ShouldStartWith("Đạo hàm của hàm số xxx");
        c.Title.ShouldBe(title);
        c.MessageCount.ShouldBe(2);
    }

    [Fact]
    public void Conversation_FullWhenNoRoomForPair_AndRejectsBeyondMax()
    {
        var now = DateTimeOffset.UtcNow;
        var c = AiConversation.Start(Guid.NewGuid(), "t", null, null, now);
        for (var i = 0; i < AiConversation.MaxMessages - 2; i++)
        {
            c.RegisterMessage(now);
        }

        c.IsFull.ShouldBeFalse();
        c.RegisterMessage(now);
        c.IsFull.ShouldBeTrue();
        c.RegisterMessage(now);
        Should.Throw<TutorPlatform.Domain.Common.DomainException>(() => c.RegisterMessage(now));
    }

    [Fact]
    public void Conversation_NextTimestamp_IsStrictlyIncreasingEvenWithFrozenClock()
    {
        var now = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var c = AiConversation.Start(Guid.NewGuid(), null, null, null, now);

        var first = c.NextTimestamp(now);
        c.RegisterMessage(first);
        var second = c.NextTimestamp(now);

        second.ShouldBeGreaterThan(first);
        (second - first).ShouldBeGreaterThanOrEqualTo(TimeSpan.FromTicks(10));
    }

    [Fact]
    public void Conversation_RejectsBlankOrOverlongTitle()
    {
        var c = AiConversation.Start(Guid.NewGuid(), null, null, null, DateTimeOffset.UtcNow);

        Should.Throw<TutorPlatform.Domain.Common.DomainException>(() => c.Rename("  "));
        Should.Throw<TutorPlatform.Domain.Common.DomainException>(() =>
            c.Rename(new string('a', 121))
        );
        c.Rename(" Tiêu đề ");
        c.Title.ShouldBe("Tiêu đề");
    }
}
