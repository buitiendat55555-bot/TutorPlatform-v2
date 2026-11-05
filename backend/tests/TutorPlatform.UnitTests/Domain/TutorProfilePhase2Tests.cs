using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Phần mở rộng giai đoạn 2 của hồ sơ gia sư: video, điểm đánh giá, nộp lại, bằng cấp, lịch rảnh.</summary>
public class TutorProfilePhase2Tests
{
    private static readonly TimeZoneInfo Vn = DomainTestData.VietnamTimeZone;

    private static TutorProfile NewTutor() =>
        TutorProfile.Create(Guid.NewGuid(), 200_000m, TeachingMode.Online);

    private static TimeOnly T(int hour, int minute = 0) => new(hour, minute);

    [Theory]
    [InlineData("https://www.youtube.com/watch?v=abc123")]
    [InlineData("https://youtu.be/abc123")]
    [InlineData("https://vimeo.com/123456")]
    [InlineData("https://player.vimeo.com/video/123456")]
    public void SetIntroVideo_AllowedHttpsHost_IsStored(string url)
    {
        var tutor = NewTutor();

        tutor.SetIntroVideo($"  {url}  ");

        tutor.IntroVideoUrl.ShouldBe(url);
    }

    [Theory]
    [InlineData("http://www.youtube.com/watch?v=abc")]
    [InlineData("https://evil.example.com/video.mp4")]
    [InlineData("https://youtube.com.evil.com/x")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://user:pass@www.youtube.com/watch?v=abc")]
    [InlineData("https://www.youtube.com:8443/watch?v=abc")]
    [InlineData("khong-phai-url")]
    public void SetIntroVideo_InvalidUrl_Throws(string url)
    {
        var tutor = NewTutor();

        Should
            .Throw<DomainException>(() => tutor.SetIntroVideo(url))
            .Code.ShouldBe("tutor.invalid_intro_video");
        tutor.IntroVideoUrl.ShouldBeNull();
    }

    [Fact]
    public void SetIntroVideo_TooLong_Throws()
    {
        var url = "https://www.youtube.com/watch?v=" + new string('a', 500);

        Should.Throw<DomainException>(() => NewTutor().SetIntroVideo(url));
    }

    [Fact]
    public void SetIntroVideo_Empty_ClearsVideo()
    {
        var tutor = NewTutor();
        tutor.SetIntroVideo("https://youtu.be/abc");

        tutor.SetIntroVideo("  ");

        tutor.IntroVideoUrl.ShouldBeNull();
    }

    [Fact]
    public void NewProfile_HasNoRating()
    {
        var tutor = NewTutor();

        tutor.RatingAverage.ShouldBe(0m);
        tutor.ReviewCount.ShouldBe(0);
    }

    [Fact]
    public void ApplyRating_RoundsToTwoDecimals()
    {
        var tutor = NewTutor();

        tutor.ApplyRating(13m / 3m, 3);

        tutor.RatingAverage.ShouldBe(4.33m);
        tutor.ReviewCount.ShouldBe(3);
    }

    public static TheoryData<decimal, int> InvalidRatings =>
        new()
        {
            { 0m, 1 },
            { 5.01m, 2 },
            { 4m, 0 },
            { 0m, -1 },
            { 0.5m, 1 },
        };

    [Theory]
    [MemberData(nameof(InvalidRatings))]
    public void ApplyRating_Invalid_Throws(decimal average, int count)
    {
        Should
            .Throw<DomainException>(() => NewTutor().ApplyRating(average, count))
            .Code.ShouldBe("tutor.invalid_rating");
    }

    [Fact]
    public void ApplyRating_ZeroReviews_ResetsToZero()
    {
        var tutor = NewTutor();
        tutor.ApplyRating(5m, 1);

        tutor.ApplyRating(0m, 0);

        tutor.RatingAverage.ShouldBe(0m);
        tutor.ReviewCount.ShouldBe(0);
    }

    [Fact]
    public void Resubmit_FromRejected_ReturnsToPending_AndClearsReason()
    {
        var tutor = NewTutor();
        tutor.Reject("Thiếu bằng cấp");

        tutor.Resubmit();

        tutor.Status.ShouldBe(TutorStatus.Pending);
        tutor.RejectionReason.ShouldBeNull();
    }

    [Fact]
    public void Resubmit_WhenNotRejected_Throws()
    {
        var pending = NewTutor();
        var approved = NewTutor();
        approved.Approve();

        Should.Throw<DomainException>(pending.Resubmit).Code.ShouldBe("tutor.invalid_status");
        Should.Throw<DomainException>(approved.Resubmit).Code.ShouldBe("tutor.invalid_status");
        approved.Status.ShouldBe(TutorStatus.Approved);
    }

    [Fact]
    public void AddCertificate_Valid_IsStored()
    {
        var tutor = NewTutor();
        var at = new DateTimeOffset(2026, 11, 4, 15, 0, 0, TimeSpan.FromHours(7));

        var cert = tutor.AddCertificate(
            "  Bằng cử nhân Sư phạm Toán ",
            "abc.pdf",
            "bang.pdf",
            "application/pdf",
            1024,
            at
        );

        tutor.Certificates.ShouldHaveSingleItem().ShouldBeSameAs(cert);
        cert.TutorProfileId.ShouldBe(tutor.Id);
        cert.Title.ShouldBe("Bằng cử nhân Sư phạm Toán");
        cert.StorageKey.ShouldBe("abc.pdf");
        cert.SizeBytes.ShouldBe(1024);
        cert.UploadedAt.ShouldBe(at);
        cert.UploadedAt.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void AddCertificate_AtMostTen()
    {
        var tutor = NewTutor();
        for (var i = 0; i < TutorProfile.MaxCertificates; i++)
        {
            AddCert(tutor);
        }

        Should
            .Throw<DomainException>(() => AddCert(tutor))
            .Code.ShouldBe("tutor.too_many_certificates");
        tutor.Certificates.Count.ShouldBe(10);
    }

    [Theory]
    [InlineData(" ", "k", 10)]
    [InlineData("Bằng", " ", 10)]
    [InlineData("Bằng", "k", 0)]
    [InlineData("Bằng", "k", TutorCertificate.MaxFileSizeBytes + 1)]
    public void AddCertificate_Invalid_Throws(string title, string key, long size)
    {
        Should.Throw<DomainException>(() =>
            NewTutor()
                .AddCertificate(title, key, "a.pdf", "application/pdf", size, DateTimeOffset.UtcNow)
        );
    }

    [Fact]
    public void RemoveCertificate_ReturnsRemoved_OrNullForOthers()
    {
        var tutor = NewTutor();
        var cert = AddCert(tutor);

        tutor.RemoveCertificate(Guid.NewGuid()).ShouldBeNull();
        tutor.RemoveCertificate(cert.Id).ShouldBeSameAs(cert);
        tutor.Certificates.ShouldBeEmpty();
    }

    [Fact]
    public void ReplaceAvailability_ReplacesWholeSet_Sorted()
    {
        var tutor = NewTutor();
        tutor.ReplaceAvailability([(DayOfWeek.Sunday, T(8), T(10))]);

        tutor.ReplaceAvailability([
            (DayOfWeek.Tuesday, T(19), T(21)),
            (DayOfWeek.Monday, T(18), T(20, 30)),
            // Chạm mép khung trước được (không chồng lấn).
            (DayOfWeek.Monday, T(20, 30), T(22)),
        ]);

        tutor
            .Availability.Select(a => (a.DayOfWeek, a.StartTime, a.EndTime))
            .ShouldBe([
                (DayOfWeek.Monday, T(18), T(20, 30)),
                (DayOfWeek.Monday, T(20, 30), T(22)),
                (DayOfWeek.Tuesday, T(19), T(21)),
            ]);
        tutor.Availability.ShouldAllBe(a => a.TutorProfileId == tutor.Id);
    }

    [Fact]
    public void ReplaceAvailability_Empty_ClearsAll()
    {
        var tutor = NewTutor();
        tutor.ReplaceAvailability([(DayOfWeek.Sunday, T(8), T(10))]);

        tutor.ReplaceAvailability([]);

        tutor.Availability.ShouldBeEmpty();
    }

    public static TheoryData<int, int, int, int> InvalidSlots =>
        new()
        {
            { 10, 0, 10, 0 }, // bắt đầu = kết thúc
            { 11, 0, 10, 0 }, // bắt đầu sau kết thúc
            { 10, 15, 11, 0 }, // lệch bước 30 phút
            { 10, 0, 11, 45 },
        };

    [Theory]
    [MemberData(nameof(InvalidSlots))]
    public void ReplaceAvailability_InvalidSlot_Throws(int sh, int sm, int eh, int em)
    {
        var tutor = NewTutor();
        tutor.ReplaceAvailability([(DayOfWeek.Sunday, T(8), T(10))]);

        Should
            .Throw<DomainException>(() =>
                tutor.ReplaceAvailability([(DayOfWeek.Monday, T(sh, sm), T(eh, em))])
            )
            .Code.ShouldBe("tutor.invalid_availability_slot");
        // Lỗi không làm mất lịch cũ.
        tutor.Availability.ShouldHaveSingleItem().DayOfWeek.ShouldBe(DayOfWeek.Sunday);
    }

    [Fact]
    public void ReplaceAvailability_UndefinedDay_Throws()
    {
        Should.Throw<DomainException>(() =>
            NewTutor().ReplaceAvailability([((DayOfWeek)7, T(8), T(10))])
        );
    }

    [Fact]
    public void ReplaceAvailability_OverlapSameDay_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                NewTutor()
                    .ReplaceAvailability([
                        (DayOfWeek.Monday, T(8), T(10)),
                        (DayOfWeek.Monday, T(9, 30), T(11)),
                    ])
            )
            .Code.ShouldBe("tutor.overlapping_availability");
    }

    [Fact]
    public void ReplaceAvailability_SameHoursOtherDays_IsAllowed()
    {
        var tutor = NewTutor();

        tutor.ReplaceAvailability([
            (DayOfWeek.Monday, T(8), T(10)),
            (DayOfWeek.Tuesday, T(8), T(10)),
        ]);

        tutor.Availability.Count.ShouldBe(2);
    }

    [Fact]
    public void ReplaceAvailability_MoreThan50_Throws()
    {
        var slots = Enumerable
            .Range(0, 51)
            .Select(i => ((DayOfWeek)(i % 7), T(i / 7), T(i / 7, 30)));

        Should
            .Throw<DomainException>(() => NewTutor().ReplaceAvailability(slots))
            .Code.ShouldBe("tutor.too_many_availability_slots");
    }

    [Fact]
    public void IsAvailable_ConvertsUtcToLocalTime()
    {
        var tutor = NewTutor();
        // Thứ Hai 18:00–21:00 giờ Việt Nam = 11:00–14:00 UTC.
        tutor.ReplaceAvailability([(DayOfWeek.Monday, T(18), T(21))]);
        var monday18Local = new DateTimeOffset(2026, 11, 9, 18, 0, 0, TimeSpan.FromHours(7));
        var monday11Utc = new DateTimeOffset(2026, 11, 9, 11, 0, 0, TimeSpan.Zero);

        tutor.IsAvailable(monday18Local, monday18Local.AddHours(3), Vn).ShouldBeTrue();
        tutor.IsAvailable(monday11Utc, monday11Utc.AddMinutes(90), Vn).ShouldBeTrue();
        // Vượt khỏi khung.
        tutor
            .IsAvailable(monday18Local.AddHours(2), monday18Local.AddHours(4), Vn)
            .ShouldBeFalse();
        tutor
            .IsAvailable(monday18Local.AddMinutes(-30), monday18Local.AddHours(1), Vn)
            .ShouldBeFalse();
        // Đúng giờ nhưng sai thứ.
        tutor
            .IsAvailable(monday18Local.AddDays(1), monday18Local.AddDays(1).AddHours(1), Vn)
            .ShouldBeFalse();
        // Khoảng rỗng/ngược.
        tutor.IsAvailable(monday18Local, monday18Local, Vn).ShouldBeFalse();
    }

    [Fact]
    public void IsAvailable_SpansAdjacentSlotsSameDay_ButNotAGap()
    {
        var tutor = NewTutor();
        tutor.ReplaceAvailability([
            (DayOfWeek.Monday, T(10), T(12)),
            (DayOfWeek.Monday, T(8), T(10)),
            (DayOfWeek.Monday, T(12, 30), T(14)),
            (DayOfWeek.Monday, T(14), T(15)),
        ]);
        var monday = new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.FromHours(7));

        // 09:00–11:00 vắt qua 08–10 và 10–12.
        tutor.IsAvailable(monday.AddHours(9), monday.AddHours(11), Vn).ShouldBeTrue();
        tutor.IsAvailable(monday.AddHours(8), monday.AddHours(12), Vn).ShouldBeTrue();
        // Khối sau: 13:00–15:00 vắt qua 12:30–14 và 14–15.
        tutor.IsAvailable(monday.AddHours(13), monday.AddHours(15), Vn).ShouldBeTrue();
        // 11:00–13:00 dính khoảng trống 12:00–12:30.
        tutor.IsAvailable(monday.AddHours(11), monday.AddHours(13), Vn).ShouldBeFalse();
        tutor.IsAvailable(monday.AddHours(14), monday.AddHours(16), Vn).ShouldBeFalse();
    }

    [Fact]
    public void IsAvailable_DoesNotSpanTwoAdjacentSlots_AcrossMidnight()
    {
        var tutor = NewTutor();
        tutor.ReplaceAvailability([
            (DayOfWeek.Monday, T(22), T(23, 30)),
            (DayOfWeek.Tuesday, T(0), T(2)),
        ]);
        var start = new DateTimeOffset(2026, 11, 9, 23, 0, 0, TimeSpan.FromHours(7));

        tutor.IsAvailable(start, start.AddHours(1), Vn).ShouldBeFalse();
    }

    private static TutorCertificate AddCert(TutorProfile tutor) =>
        tutor.AddCertificate(
            "Chứng chỉ",
            $"{Guid.NewGuid():N}.pdf",
            "a.pdf",
            "application/pdf",
            100,
            DateTimeOffset.UtcNow
        );
}
