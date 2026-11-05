using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

public sealed record SubjectSeed(string Name, string Slug);

public sealed record GradeLevelSeed(string Name, string Slug, int SortOrder);

/// <summary>Một cặp môn + cấp học (theo slug) mà gia sư demo dạy.</summary>
public sealed record TeachingSeed(string SubjectSlug, string GradeLevelSlug);

public sealed record DemoStudentSeed(string Email, string FullName);

public sealed record DemoTutorSeed(
    string Email,
    string FullName,
    decimal HourlyRate,
    TeachingMode TeachingMode,
    string? Area,
    int YearsOfExperience,
    string Bio,
    bool Approved,
    IReadOnlyList<TeachingSeed> Teaches,
    IReadOnlyList<AvailabilitySeed> Availability,
    string? IntroVideoUrl
);

/// <summary>Một khung rảnh hằng tuần (giờ địa phương Asia/Ho_Chi_Minh).</summary>
public sealed record AvailabilitySeed(DayOfWeek Day, TimeOnly Start, TimeOnly End);

/// <summary>Trạng thái đích của một lịch đặt demo.</summary>
public enum DemoBookingOutcome
{
    /// <summary>Đã học xong mọi buổi (trong quá khứ), có đánh giá nếu <see cref="DemoBookingSeed.Rating"/> có giá trị.</summary>
    Completed,

    /// <summary>Gia sư đã xác nhận, các buổi ở tương lai.</summary>
    Confirmed,

    /// <summary>Chờ gia sư xác nhận, buổi đầu ở tương lai.</summary>
    Pending,

    /// <summary>
    /// Buổi duy nhất đã qua giờ, gia sư đánh dấu hoàn thành lúc seed rồi học viên mở khiếu nại (lý do là
    /// <see cref="DemoBookingSeed.Comment"/>) — tiền còn giữ ở escrow chờ admin xử lý.
    /// </summary>
    Disputed,
}

/// <summary>Yêu cầu rút tiền mẫu (trạng thái <c>Requested</c>) của một tài khoản demo.</summary>
public sealed record DemoWithdrawalSeed(
    string Email,
    decimal Amount,
    string BankName,
    string BankAccount,
    string AccountHolder
);

/// <summary>
/// Một tin nhắn văn bản mẫu: <see cref="FromStudent"/> = học viên gửi (ngược lại gia sư); gửi cách "bây giờ"
/// <see cref="MinutesAgo"/> phút.
/// </summary>
public sealed record DemoMessageSeed(bool FromStudent, int MinutesAgo, string Content);

/// <summary>
/// Hội thoại mẫu giữa học viên và gia sư demo (theo email). <see cref="TutorHasReadAll"/> = <c>false</c> ⇒ gia sư chưa
/// đọc tin cuối của học viên (có thông báo <c>NewMessage</c> chưa đọc); học viên luôn đã đọc hết.
/// </summary>
public sealed record DemoConversationSeed(
    string StudentEmail,
    string TutorEmail,
    bool TutorHasReadAll,
    IReadOnlyList<DemoMessageSeed> Messages
);

/// <summary>
/// Lịch đặt demo giữa học viên và gia sư demo (theo email). Ngày buổi đầu tính tương đối với "hôm nay" theo giờ Việt
/// Nam (<see cref="StartDayOffset"/> âm = quá khứ); giờ bắt đầu là đầu khung rảnh đầu tiên của ngày đó đủ dài.
/// </summary>
public sealed record DemoBookingSeed(
    string StudentEmail,
    string TutorEmail,
    TeachingSeed Teaching,
    BookingMode Mode,
    int StartDayOffset,
    int DurationMinutes,
    int Weeks,
    DemoBookingOutcome Outcome,
    int? Rating = null,
    string? Comment = null
);

/// <summary>
/// Toàn bộ dữ liệu seed (chuỗi tiếng Việt tập trung ở đây). Danh mục so khớp theo slug, tài khoản demo theo email.
/// </summary>
public static class SeedData
{
    public const string DemoEmailDomain = "demo.tutorplatform.local";

    public const string AdminFullName = "Quản trị viên";

    public static IReadOnlyList<SubjectSeed> Subjects { get; } =
    [
        new("Toán", "toan"),
        new("Ngữ văn", "ngu-van"),
        new("Tiếng Anh", "tieng-anh"),
        new("Vật lý", "vat-ly"),
        new("Hoá học", "hoa-hoc"),
        new("Sinh học", "sinh-hoc"),
        new("Tin học", "tin-hoc"),
        new("Lịch sử", "lich-su"),
        new("Địa lý", "dia-ly"),
        new("IELTS", "ielts"),
        new("TOEIC", "toeic"),
        new("Lập trình", "lap-trinh"),
    ];

    public static IReadOnlyList<GradeLevelSeed> GradeLevels { get; } =
    [
        new("Tiểu học", "tieu-hoc", 1),
        new("THCS", "thcs", 2),
        new("THPT", "thpt", 3),
        new("Luyện thi đại học", "luyen-thi-dai-hoc", 4),
        new("Đại học", "dai-hoc", 5),
        new("Người đi làm", "nguoi-di-lam", 6),
    ];

    public static IReadOnlyList<DemoStudentSeed> Students { get; } =
    [
        new(Demo("minhanh.nguyen"), "Nguyễn Minh Anh"),
        new(Demo("giabao.tran"), "Trần Gia Bảo"),
        new(Demo("khanhlinh.le"), "Lê Khánh Linh"),
    ];

    public static IReadOnlyList<DemoTutorSeed> Tutors { get; } =
    [
        new(
            Demo("lan.nguyen"),
            "Nguyễn Thị Lan",
            250_000m,
            TeachingMode.Both,
            "Hà Nội",
            6,
            "Giáo viên Toán THPT, 6 năm luyện thi đại học, chú trọng phương pháp tư duy.",
            Approved: true,
            [new("toan", "thcs"), new("toan", "thpt"), new("toan", "luyen-thi-dai-hoc")],
            Evenings(18, 21, weekendMorning: true),
            "https://www.youtube.com/watch?v=lanToanDemo1"
        ),
        new(
            Demo("quan.tran"),
            "Trần Minh Quân",
            400_000m,
            TeachingMode.Online,
            null,
            5,
            "IELTS 8.0, kinh nghiệm luyện thi IELTS và tiếng Anh giao tiếp cho người đi làm.",
            Approved: true,
            [new("ielts", "thpt"), new("ielts", "nguoi-di-lam"), new("tieng-anh", "nguoi-di-lam")],
            Evenings(19, 22, weekendMorning: true),
            "https://youtu.be/quanIeltsDm1"
        ),
        new(
            Demo("phuc.le"),
            "Lê Hoàng Phúc",
            300_000m,
            TeachingMode.Offline,
            "TP. Hồ Chí Minh",
            4,
            "Thạc sĩ Vật lý, dạy Lý và Hoá THPT, nhiều học sinh đạt giải cấp thành phố.",
            Approved: true,
            [new("vat-ly", "thpt"), new("hoa-hoc", "thpt")],
            Evenings(17, 21, weekendMorning: false),
            "https://www.youtube.com/watch?v=phucVatLyDm1"
        ),
        new(
            Demo("ha.pham"),
            "Phạm Thu Hà",
            180_000m,
            TeachingMode.Both,
            "Đà Nẵng",
            3,
            "Sinh viên năm cuối sư phạm Ngữ văn, kiên nhẫn, dạy chắc kiến thức nền.",
            Approved: true,
            [new("ngu-van", "tieu-hoc"), new("ngu-van", "thcs")],
            Evenings(18, 20, weekendMorning: true),
            "https://www.youtube.com/watch?v=haNguVanDm01"
        ),
        new(
            Demo("ducanh.vo"),
            "Võ Đức Anh",
            500_000m,
            TeachingMode.Online,
            null,
            8,
            "Kỹ sư phần mềm 8 năm, hướng dẫn lập trình C#, Python cho sinh viên và người đi làm.",
            Approved: false,
            [new("lap-trinh", "dai-hoc"), new("lap-trinh", "nguoi-di-lam")],
            Evenings(20, 22, weekendMorning: true),
            null
        ),
        new(
            Demo("mai.dang"),
            "Đặng Ngọc Mai",
            150_000m,
            TeachingMode.Offline,
            "Hà Nội",
            2,
            "Dạy tiếng Anh cho học sinh tiểu học qua trò chơi và bài hát.",
            Approved: false,
            [new("tieng-anh", "tieu-hoc")],
            Evenings(17, 19, weekendMorning: true),
            null
        ),
    ];

    /// <summary>
    /// Lịch đặt mẫu, tất cả đã trả qua cổng giả lập (tiền vào escrow): 3 lịch đã hoàn thành có đánh giá và đã giải
    /// ngân (gia sư Lan 2, Quân 1), 1 lịch định kỳ đã xác nhận ở tương lai, 2 lịch chờ xác nhận, 1 lịch hôm qua đang bị
    /// khiếu nại. Không trùng giờ của cùng gia sư hay cùng học viên.
    /// </summary>
    public static IReadOnlyList<DemoBookingSeed> Bookings { get; } =
    [
        new(
            Demo("minhanh.nguyen"),
            Demo("lan.nguyen"),
            new("toan", "thpt"),
            BookingMode.Online,
            StartDayOffset: -16,
            DurationMinutes: 90,
            Weeks: 2,
            DemoBookingOutcome.Completed,
            Rating: 5,
            Comment: "Cô Lan giảng rất dễ hiểu, em đã nắm chắc phần hàm số và biết cách trình bày bài."
        ),
        new(
            Demo("khanhlinh.le"),
            Demo("lan.nguyen"),
            new("toan", "luyen-thi-dai-hoc"),
            BookingMode.Offline,
            StartDayOffset: -4,
            DurationMinutes: 120,
            Weeks: 1,
            DemoBookingOutcome.Completed,
            Rating: 4,
            Comment: "Buổi ôn thi hiệu quả, nhiều dạng bài hay. Mong cô cho thêm bài tập về nhà."
        ),
        new(
            Demo("giabao.tran"),
            Demo("quan.tran"),
            new("ielts", "thpt"),
            BookingMode.Online,
            StartDayOffset: -6,
            DurationMinutes: 90,
            Weeks: 1,
            DemoBookingOutcome.Completed,
            Rating: 5,
            Comment: "Thầy sửa bài Speaking rất kỹ, chỉ ra đúng lỗi phát âm của em."
        ),
        new(
            Demo("minhanh.nguyen"),
            Demo("phuc.le"),
            new("vat-ly", "thpt"),
            BookingMode.Offline,
            StartDayOffset: 3,
            DurationMinutes: 90,
            Weeks: 4,
            DemoBookingOutcome.Confirmed
        ),
        new(
            Demo("giabao.tran"),
            Demo("ha.pham"),
            new("ngu-van", "thcs"),
            BookingMode.Online,
            StartDayOffset: 5,
            DurationMinutes: 60,
            Weeks: 1,
            DemoBookingOutcome.Pending
        ),
        new(
            Demo("khanhlinh.le"),
            Demo("quan.tran"),
            new("ielts", "thpt"),
            BookingMode.Online,
            StartDayOffset: 2,
            DurationMinutes: 60,
            Weeks: 1,
            DemoBookingOutcome.Pending
        ),
        new(
            Demo("giabao.tran"),
            Demo("phuc.le"),
            new("vat-ly", "thpt"),
            BookingMode.Offline,
            StartDayOffset: -1,
            DurationMinutes: 60,
            Weeks: 1,
            DemoBookingOutcome.Disputed,
            Comment: "Gia sư đến muộn 30 phút và kết thúc sớm, em đề nghị xem xét hoàn tiền buổi này."
        ),
    ];

    /// <summary>Yêu cầu rút tiền đang chờ duyệt của gia sư Lan (trích từ tiền đã giải ngân).</summary>
    public static DemoWithdrawalSeed Withdrawal { get; } =
        new(Demo("lan.nguyen"), 200_000m, "Vietcombank", "0011223344556", "NGUYEN THI LAN");

    /// <summary>
    /// Hội thoại mẫu (GD4): Minh Anh hỏi thầy Phúc về lịch Vật lý đã xác nhận (cả hai đã đọc hết); Khánh Linh hỏi thầy
    /// Quân về lịch IELTS chờ xác nhận (tin cuối gia sư chưa đọc).
    /// </summary>
    public static IReadOnlyList<DemoConversationSeed> Conversations { get; } =
    [
        new(
            Demo("minhanh.nguyen"),
            Demo("phuc.le"),
            TutorHasReadAll: true,
            [
                new(
                    true,
                    2_880,
                    "Em chào thầy ạ, em muốn ôn lại phần dao động điều hoà trước khi lên lớp 12."
                ),
                new(
                    false,
                    2_850,
                    "Chào em, thầy dạy được. Em đặt lịch 4 buổi, mỗi tuần một buổi nhé."
                ),
                new(true, 2_820, "Dạ em đặt rồi ạ. Em cần chuẩn bị gì cho buổi đầu không thầy?"),
                new(
                    false,
                    1_440,
                    "Em mang theo đề kiểm tra gần nhất, thầy xem em còn yếu phần nào để bắt đầu."
                ),
            ]
        ),
        new(
            Demo("khanhlinh.le"),
            Demo("quan.tran"),
            TutorHasReadAll: false,
            [
                new(
                    true,
                    180,
                    "Chào thầy, em đang luyện IELTS mục tiêu 6.5, Writing Task 2 của em còn yếu."
                ),
                new(
                    false,
                    150,
                    "Chào Linh, em gửi thầy một bài viết gần đây để thầy xem trước nhé."
                ),
                new(true, 20, "Dạ em vừa đặt lịch buổi đầu rồi ạ, nhờ thầy xác nhận giúp em với."),
            ]
        ),
    ];

    private static string Demo(string localPart) => $"{localPart}@{DemoEmailDomain}";

    /// <summary>
    /// Lịch rảnh hằng tuần: thứ Hai–Sáu từ <paramref name="fromHour"/> tới <paramref name="toHour"/>; cuối tuần
    /// 8:00–11:00 và 14:00–17:00 (hoặc chỉ 14:00–18:00). Ngày nào cũng có ít nhất một khung ≥ 2 giờ.
    /// </summary>
    private static List<AvailabilitySeed> Evenings(int fromHour, int toHour, bool weekendMorning)
    {
        var slots = new List<AvailabilitySeed>();
        for (var day = DayOfWeek.Monday; day <= DayOfWeek.Friday; day++)
        {
            slots.Add(new(day, new TimeOnly(fromHour, 0), new TimeOnly(toHour, 0)));
        }

        foreach (var day in new[] { DayOfWeek.Saturday, DayOfWeek.Sunday })
        {
            if (weekendMorning)
            {
                slots.Add(new(day, new TimeOnly(8, 0), new TimeOnly(11, 0)));
                slots.Add(new(day, new TimeOnly(14, 0), new TimeOnly(17, 0)));
            }
            else
            {
                slots.Add(new(day, new TimeOnly(14, 0), new TimeOnly(18, 0)));
            }
        }

        return slots;
    }
}
