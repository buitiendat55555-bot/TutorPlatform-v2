using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Tutors;

/// <summary>
/// Hồ sơ gia sư (aggregate root), 1-1 với tài khoản người dùng. Tạo mới ở trạng thái
/// <see cref="TutorStatus.Pending"/>; admin <see cref="Approve"/> hoặc <see cref="Reject"/> (chỉ từ Pending).
/// </summary>
public sealed class TutorProfile : AuditableEntity
{
    /// <summary>Trần học phí/giờ (VND) — chặn nhập nhầm số quá lớn.</summary>
    public const decimal MaxHourlyRate = 10_000_000m;
    public const int MaxYearsOfExperience = 80;
    public const int BioMaxLength = 4000;
    public const int AreaMaxLength = 200;
    public const int RejectionReasonMaxLength = 1000;
    public const int IntroVideoUrlMaxLength = 500;
    public const int MaxCertificates = 10;
    public const int MaxAvailabilitySlots = 50;
    public const int MaxSubjects = 20;

    /// <summary>Bước thời gian của khung rảnh và giờ học (phút).</summary>
    public const int SlotStepMinutes = 30;

    /// <summary>Máy chủ video được phép cho video giới thiệu (nhúng được ở web/mobile).</summary>
    private static readonly HashSet<string> AllowedVideoHosts = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        "youtube.com",
        "www.youtube.com",
        "m.youtube.com",
        "youtu.be",
        "vimeo.com",
        "www.vimeo.com",
        "player.vimeo.com",
    };

    private readonly List<TutorSubject> _subjects = [];
    private readonly List<TutorCertificate> _certificates = [];
    private readonly List<TutorAvailability> _availability = [];

    private TutorProfile() { }

    private TutorProfile(Guid userId)
    {
        UserId = userId;
        Status = TutorStatus.Pending;
    }

    public Guid UserId { get; private set; }

    public string? Bio { get; private set; }

    /// <summary>Học phí mỗi giờ, VND nguyên, &gt; 0.</summary>
    public decimal HourlyRate { get; private set; }

    public int YearsOfExperience { get; private set; }

    public TeachingMode TeachingMode { get; private set; }

    /// <summary>Khu vực dạy trực tiếp (bắt buộc khi có dạy offline).</summary>
    public string? Area { get; private set; }

    public TutorStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    /// <summary>Video giới thiệu (https, chỉ YouTube/Vimeo).</summary>
    public string? IntroVideoUrl { get; private set; }

    /// <summary>Điểm đánh giá trung bình (0 khi chưa có đánh giá), 2 chữ số thập phân.</summary>
    public decimal RatingAverage { get; private set; }

    public int ReviewCount { get; private set; }

    /// <summary>
    /// Văn bản dùng để gợi ý bằng embedding (giới thiệu, môn–cấp, hình thức, khu vực, kinh nghiệm) hoặc trạng thái duyệt đã đổi,
    /// cần đồng bộ lại vector. Đặt trong cùng giao dịch với thay đổi; <c>TutorEmbeddingSyncWorker</c> nhận việc (lease) và chỉ xoá cờ sau khi ghi embedding (A15).
    /// Hồ sơ mới mặc định cần đồng bộ.
    /// </summary>
    public bool EmbeddingStale { get; private set; } = true;

    /// <summary>
    /// Worker đang giữ hồ sơ này tới mốc này (lease): <c>embedding_stale</c> chỉ được xoá SAU khi đã ghi embedding và nếu lease
    /// còn nguyên. Mọi lần sửa nội dung xoá lease (<see cref="MarkEmbeddingStale"/>) nên bản sửa giữa chừng không bị mất.
    /// </summary>
    public DateTimeOffset? EmbeddingClaimedUntil { get; private set; }

    private void MarkEmbeddingStale()
    {
        EmbeddingStale = true;
        EmbeddingClaimedUntil = null;
    }

    public IReadOnlyCollection<TutorSubject> Subjects => _subjects.AsReadOnly();

    public IReadOnlyCollection<TutorCertificate> Certificates => _certificates.AsReadOnly();

    /// <summary>Các khung rảnh hằng tuần (giờ địa phương).</summary>
    public IReadOnlyCollection<TutorAvailability> Availability => _availability.AsReadOnly();

    public static TutorProfile Create(
        Guid userId,
        decimal hourlyRate,
        TeachingMode teachingMode,
        string? bio = null,
        int yearsOfExperience = 0,
        string? area = null
    )
    {
        DomainGuard.NotEmpty(userId, "tutor.invalid_user", DomainMessages.TutorInvalidUser);

        var profile = new TutorProfile(userId);
        profile.ChangeHourlyRate(hourlyRate);
        profile.UpdateDetails(bio, yearsOfExperience, teachingMode, area);
        return profile;
    }

    public void ChangeHourlyRate(decimal hourlyRate)
    {
        if (
            hourlyRate <= 0
            || hourlyRate > MaxHourlyRate
            || decimal.Truncate(hourlyRate) != hourlyRate
        )
        {
            throw new DomainException(
                "tutor.invalid_hourly_rate",
                MessageFormat.Format(
                    DomainMessages.TutorInvalidHourlyRate,
                    MessageFormat.Vnd(MaxHourlyRate)
                )
            );
        }

        HourlyRate = hourlyRate;
    }

    public void UpdateDetails(
        string? bio,
        int yearsOfExperience,
        TeachingMode teachingMode,
        string? area
    )
    {
        if (!Enum.IsDefined(teachingMode))
        {
            throw new DomainException(
                "tutor.invalid_teaching_mode",
                DomainMessages.TutorInvalidTeachingMode
            );
        }

        if (yearsOfExperience is < 0 or > MaxYearsOfExperience)
        {
            throw new DomainException(
                "tutor.invalid_experience",
                MessageFormat.Format(DomainMessages.TutorInvalidExperience, MaxYearsOfExperience)
            );
        }

        var validBio = DomainGuard.OptionalText(
            bio,
            BioMaxLength,
            "tutor.invalid_bio",
            MessageFormat.Format(DomainMessages.TutorInvalidBio, BioMaxLength)
        );
        var validArea = DomainGuard.OptionalText(
            area,
            AreaMaxLength,
            "tutor.invalid_area",
            MessageFormat.Format(DomainMessages.TutorInvalidArea, AreaMaxLength)
        );
        if (teachingMode != TeachingMode.Online && validArea is null)
        {
            throw new DomainException("tutor.area_required", DomainMessages.TutorAreaRequired);
        }

        if (
            Bio != validBio
            || YearsOfExperience != yearsOfExperience
            || TeachingMode != teachingMode
            || Area != validArea
        )
        {
            MarkEmbeddingStale();
        }

        Bio = validBio;
        YearsOfExperience = yearsOfExperience;
        TeachingMode = teachingMode;
        Area = validArea;
    }

    public void Approve()
    {
        EnsurePending();
        Status = TutorStatus.Approved;
        MarkEmbeddingStale();
        RejectionReason = null;
    }

    public void Reject(string reason)
    {
        EnsurePending();
        RejectionReason = DomainGuard.RequiredText(
            reason,
            RejectionReasonMaxLength,
            "tutor.rejection_reason_required",
            MessageFormat.Format(
                DomainMessages.TutorRejectionReasonRequired,
                RejectionReasonMaxLength
            )
        );
        Status = TutorStatus.Rejected;
        MarkEmbeddingStale();
    }

    public void AddSubject(Guid subjectId, Guid gradeLevelId)
    {
        DomainGuard.NotEmpty(subjectId, "tutor.invalid_subject", DomainMessages.InvalidSubject);
        DomainGuard.NotEmpty(
            gradeLevelId,
            "tutor.invalid_grade_level",
            DomainMessages.InvalidGradeLevel
        );
        if (_subjects.Exists(s => s.SubjectId == subjectId && s.GradeLevelId == gradeLevelId))
        {
            throw new DomainException(
                "tutor.duplicate_subject",
                DomainMessages.TutorDuplicateSubject
            );
        }

        _subjects.Add(new TutorSubject(Id, subjectId, gradeLevelId));
        MarkEmbeddingStale();
    }

    public void RemoveSubject(Guid subjectId, Guid gradeLevelId)
    {
        if (
            _subjects.RemoveAll(s => s.SubjectId == subjectId && s.GradeLevelId == gradeLevelId) > 0
        )
        {
            MarkEmbeddingStale();
        }
    }

    /// <summary>Gia sư có dạy môn <paramref name="subjectId"/> cho cấp <paramref name="gradeLevelId"/>.</summary>
    public bool Teaches(Guid subjectId, Guid gradeLevelId) =>
        _subjects.Exists(s => s.SubjectId == subjectId && s.GradeLevelId == gradeLevelId);

    /// <summary>Hồ sơ bị từ chối được sửa ⇒ nộp lại, quay về <see cref="TutorStatus.Pending"/> (D12).</summary>
    public void Resubmit()
    {
        if (Status != TutorStatus.Rejected)
        {
            throw new DomainException(
                "tutor.invalid_status",
                DomainMessages.TutorResubmitInvalidStatus
            );
        }

        Status = TutorStatus.Pending;
        RejectionReason = null;
        MarkEmbeddingStale();
    }

    /// <summary>Đặt/xoá (<c>null</c> hoặc rỗng) video giới thiệu: URL https của YouTube hoặc Vimeo.</summary>
    public void SetIntroVideo(string? url)
    {
        var trimmed = url?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            IntroVideoUrl = null;
            return;
        }

        if (!IsAllowedIntroVideoUrl(trimmed))
        {
            throw new DomainException(
                "tutor.invalid_intro_video",
                MessageFormat.Format(DomainMessages.TutorInvalidIntroVideo, IntroVideoUrlMaxLength)
            );
        }

        IntroVideoUrl = trimmed;
    }

    /// <summary>
    /// URL (đã cắt khoảng trắng) hợp lệ cho video giới thiệu: tuyệt đối, https, cổng mặc định, không user-info, máy chủ
    /// YouTube/Vimeo, không vượt <see cref="IntroVideoUrlMaxLength"/>. Dùng chung cho validator tầng ứng dụng.
    /// </summary>
    public static bool IsAllowedIntroVideoUrl(string? url) =>
        url is not null
        && url.Length <= IntroVideoUrlMaxLength
        && Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && uri.IsDefaultPort
        && string.IsNullOrEmpty(uri.UserInfo)
        && AllowedVideoHosts.Contains(uri.Host);

    /// <summary>
    /// Thay toàn bộ tập môn–cấp học (tối đa <see cref="MaxSubjects"/>, không trùng). Cặp đã có được giữ nguyên, chỉ
    /// thêm cặp mới và gỡ cặp không còn (không gỡ rồi thêm lại cùng khoá trong một lần lưu).
    /// </summary>
    public void ReplaceSubjects(IEnumerable<(Guid SubjectId, Guid GradeLevelId)> subjects)
    {
        ArgumentNullException.ThrowIfNull(subjects);
        var list = subjects.ToList();
        if (list.Count > MaxSubjects)
        {
            throw new DomainException(
                "tutor.too_many_subjects",
                MessageFormat.Format(DomainMessages.TutorTooManySubjects, MaxSubjects)
            );
        }

        if (list.Distinct().Count() != list.Count)
        {
            throw new DomainException(
                "tutor.duplicate_subject",
                DomainMessages.TutorDuplicateSubject
            );
        }

        if (_subjects.RemoveAll(s => !list.Contains((s.SubjectId, s.GradeLevelId))) > 0)
        {
            MarkEmbeddingStale();
        }

        foreach (var (subjectId, gradeLevelId) in list)
        {
            if (!Teaches(subjectId, gradeLevelId))
            {
                AddSubject(subjectId, gradeLevelId);
            }
        }
    }

    /// <summary>
    /// Cập nhật điểm đánh giá từ aggregate trên bảng đánh giá (tính lại, không cộng dồn — D8). Làm tròn 2 chữ số.
    /// </summary>
    public void ApplyRating(decimal average, int count)
    {
        var valid = count switch
        {
            0 => average == 0m,
            > 0 => average is >= 1m and <= 5m,
            _ => false,
        };
        if (!valid)
        {
            throw new DomainException("tutor.invalid_rating", DomainMessages.TutorInvalidRating);
        }

        RatingAverage = Math.Round(average, 2, MidpointRounding.AwayFromZero);
        ReviewCount = count;
    }

    /// <summary>
    /// Thêm bằng cấp đã lưu file (tối đa <see cref="MaxCertificates"/>). Kiểm tra định dạng/nội dung file là việc của
    /// tầng ứng dụng (magic bytes); ở đây chỉ giữ bất biến dữ liệu.
    /// </summary>
    public TutorCertificate AddCertificate(
        string title,
        string storageKey,
        string fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset uploadedAt
    )
    {
        if (_certificates.Count >= MaxCertificates)
        {
            throw new DomainException(
                "tutor.too_many_certificates",
                MessageFormat.Format(DomainMessages.TutorTooManyCertificates, MaxCertificates)
            );
        }

        var validTitle = DomainGuard.RequiredText(
            title,
            TutorCertificate.TitleMaxLength,
            "tutor.invalid_certificate_title",
            MessageFormat.Format(
                DomainMessages.TutorInvalidCertificateTitle,
                TutorCertificate.TitleMaxLength
            )
        );
        var validKey = DomainGuard.RequiredText(
            storageKey,
            TutorCertificate.StorageKeyMaxLength,
            "tutor.invalid_certificate_file",
            DomainMessages.TutorInvalidCertificateFile
        );
        var validFileName = DomainGuard.RequiredText(
            fileName,
            TutorCertificate.FileNameMaxLength,
            "tutor.invalid_certificate_file",
            DomainMessages.TutorInvalidCertificateFile
        );
        var validContentType = DomainGuard.RequiredText(
            contentType,
            TutorCertificate.ContentTypeMaxLength,
            "tutor.invalid_certificate_file",
            DomainMessages.TutorInvalidCertificateFile
        );
        if (sizeBytes is <= 0 or > TutorCertificate.MaxFileSizeBytes)
        {
            throw new DomainException(
                "tutor.invalid_certificate_file",
                DomainMessages.TutorInvalidCertificateFile
            );
        }

        var certificate = new TutorCertificate(
            Id,
            validTitle,
            validKey,
            validFileName,
            validContentType,
            sizeBytes,
            uploadedAt.ToUniversalTime()
        );
        _certificates.Add(certificate);
        return certificate;
    }

    /// <summary>Gỡ bằng cấp; trả bản ghi đã gỡ (để xoá file) hoặc <c>null</c> nếu không thuộc hồ sơ này.</summary>
    public TutorCertificate? RemoveCertificate(Guid certificateId)
    {
        var certificate = _certificates.Find(c => c.Id == certificateId);
        if (certificate is not null)
        {
            _certificates.Remove(certificate);
        }

        return certificate;
    }

    /// <summary>
    /// Thay toàn bộ lịch rảnh hằng tuần (D2). Mỗi khung: bắt đầu &lt; kết thúc, bội số 30 phút, không chồng lấn khung
    /// khác cùng ngày (chạm mép được), tối đa <see cref="MaxAvailabilitySlots"/> khung. Tập rỗng = tạm ngưng nhận lịch.
    /// </summary>
    public void ReplaceAvailability(
        IEnumerable<(DayOfWeek Day, TimeOnly Start, TimeOnly End)> slots
    )
    {
        ArgumentNullException.ThrowIfNull(slots);
        var list = slots.ToList();
        if (list.Count > MaxAvailabilitySlots)
        {
            throw new DomainException(
                "tutor.too_many_availability_slots",
                MessageFormat.Format(
                    DomainMessages.TutorTooManyAvailabilitySlots,
                    MaxAvailabilitySlots
                )
            );
        }

        foreach (var (day, start, end) in list)
        {
            if (!Enum.IsDefined(day) || start >= end || !IsOnStep(start) || !IsOnStep(end))
            {
                throw new DomainException(
                    "tutor.invalid_availability_slot",
                    MessageFormat.Format(
                        DomainMessages.TutorInvalidAvailabilitySlot,
                        SlotStepMinutes
                    )
                );
            }
        }

        var overlaps = list.GroupBy(s => s.Day)
            .Any(g =>
            {
                var ordered = g.OrderBy(s => s.Start).ToList();
                return ordered.Zip(ordered.Skip(1)).Any(p => p.Second.Start < p.First.End);
            });
        if (overlaps)
        {
            throw new DomainException(
                "tutor.overlapping_availability",
                DomainMessages.TutorOverlappingAvailability
            );
        }

        _availability.Clear();
        _availability.AddRange(
            list.OrderBy(s => s.Day)
                .ThenBy(s => s.Start)
                .Select(s => new TutorAvailability(Id, s.Day, s.Start, s.End))
        );
    }

    /// <summary>
    /// Khoảng [<paramref name="start"/>, <paramref name="end"/>) nằm trọn trong một khung rảnh — hoặc một dải khung liền
    /// kề — khi quy đổi sang giờ địa phương <paramref name="timeZone"/> (cùng một ngày). Không xét lịch đã đặt — việc đó cần dữ liệu ngoài
    /// aggregate.
    /// </summary>
    public bool IsAvailable(DateTimeOffset start, DateTimeOffset end, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        if (end <= start)
        {
            return false;
        }

        var localStart = TimeZoneInfo.ConvertTime(start, timeZone);
        var localEnd = TimeZoneInfo.ConvertTime(end, timeZone);
        if (localStart.Date != localEnd.Date)
        {
            return false;
        }

        var from = TimeOnly.FromTimeSpan(localStart.TimeOfDay);
        var to = TimeOnly.FromTimeSpan(localEnd.TimeOfDay);
        // Gộp các khung liền kề cùng ngày (08–10 + 10–12 = 08–12): buổi 09:00–11:00 vắt qua mép hai khung vẫn hợp lệ.
        // Khung không chồng lấn (bất biến của ReplaceAvailability) nên chỉ cần nối khi đầu khung sau = cuối khung trước.
        var day = localStart.DayOfWeek;
        TimeOnly? blockStart = null;
        var blockEnd = TimeOnly.MinValue;
        foreach (var slot in _availability.Where(a => a.DayOfWeek == day).OrderBy(a => a.StartTime))
        {
            if (blockStart is null || slot.StartTime > blockEnd)
            {
                if (blockStart is { } s && from >= s && to <= blockEnd)
                {
                    return true;
                }

                blockStart = slot.StartTime;
            }

            if (slot.EndTime > blockEnd)
            {
                blockEnd = slot.EndTime;
            }
        }

        return blockStart is { } last && from >= last && to <= blockEnd;
    }

    private static bool IsOnStep(TimeOnly time) =>
        time.Second == 0
        && time.Millisecond == 0
        && time.Microsecond == 0
        && time.Nanosecond == 0
        && time.Minute % SlotStepMinutes == 0;

    private void EnsurePending()
    {
        if (Status != TutorStatus.Pending)
        {
            throw new DomainException("tutor.invalid_status", DomainMessages.TutorInvalidStatus);
        }
    }
}
