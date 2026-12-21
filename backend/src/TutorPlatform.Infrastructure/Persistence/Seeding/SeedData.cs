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
/// Khi có <see cref="StartInMinutes"/> thì bỏ qua ngày/khung: buổi đầu bắt đầu sau khoảng ngần ấy phút kể từ lúc seed
/// (làm tròn lên mốc 30 phút) — để demo có buổi "sắp diễn ra"; bỏ qua nếu rơi ngoài lịch rảnh của gia sư.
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
    string? Comment = null,
    int? StartInMinutes = null
);

/// <summary>Trạng thái đích của một bài tập demo.</summary>
public enum DemoAssignmentOutcome
{
    Open,
    Submitted,
    Graded,
}

/// <summary>
/// Bài tập demo trên lịch (chưa huỷ) giữa học viên và gia sư demo (theo email). Chỉ tạo khi lịch đó chưa có bài trùng
/// tiêu đề; <see cref="SubmissionText"/> bắt buộc khi đã nộp, điểm AI/điểm cuối theo trạng thái.
/// </summary>
public sealed record DemoAssignmentSeed(
    string StudentEmail,
    string TutorEmail,
    string Title,
    string Instructions,
    int DueInDays,
    DemoAssignmentOutcome Outcome,
    string? SubmissionText = null,
    decimal? AiScore = null,
    string? AiFeedback = null,
    decimal? FinalScore = null,
    string? TutorFeedback = null
);

/// <summary>
/// Toàn bộ dữ liệu seed (chuỗi tiếng Việt tập trung ở đây). Danh mục so khớp theo slug, tài khoản demo theo email.
/// </summary>
public static partial class SeedData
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
        .. HistoryStudents,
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
            "Giáo viên Toán với 6 năm dạy THCS, THPT và luyện thi đại học. Mình chú trọng hiểu bản chất công thức rồi mới làm bài, nên em nào mất gốc hàm số, phương trình hay hình học không gian đều có lộ trình ôn lại từng bước.",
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
            "IELTS 8.0, 5 năm luyện thi IELTS cho học sinh THPT và người đi làm, kèm tiếng Anh giao tiếp công sở. Buổi học tập trung sửa lỗi Writing và Speaking từ bài làm thật của bạn.",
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
            "Thạc sĩ Vật lý, 4 năm dạy Vật lý và Hoá học THPT. Thầy giảng từ hiện tượng thực tế đến công thức, nhiều học sinh đã đạt giải học sinh giỏi cấp thành phố.",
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
            "Sinh viên năm cuối sư phạm Ngữ văn, 3 năm kèm học sinh tiểu học và THCS. Mình kiên nhẫn, hướng dẫn tập đọc hiểu, viết đoạn và làm văn từ nền tảng.",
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
            "Kỹ sư phần mềm 8 năm kinh nghiệm, hướng dẫn lập trình C# và Python cho sinh viên đại học và người đi làm muốn chuyển nghề, học qua dự án nhỏ có thể chạy được.",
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
            "Dạy tiếng Anh cho học sinh tiểu học qua trò chơi, thẻ hình và bài hát, giúp các em quen phát âm và tự tin nói từ những buổi đầu. Đã có 2 năm kinh nghiệm.",
            Approved: false,
            [new("tieng-anh", "tieu-hoc")],
            Evenings(17, 19, weekendMorning: true),
            null
        ),
        // Gia sư bổ sung (GĐ8): phủ thêm môn/cấp, giá 160k–500k; video giới thiệu để trống (không dùng liên kết giả).
        new(
            Demo("huy.bui"),
            "Bùi Quang Huy",
            200_000m,
            TeachingMode.Both,
            "TP. Hồ Chí Minh",
            4,
            "Dạy Toán tiểu học và THCS với 4 năm kinh nghiệm, giải thích bằng hình vẽ và ví dụ đời thường để các em hiểu chứ không học vẹt. Lịch linh hoạt cả ngày.",
            Approved: true,
            [new("toan", "tieu-hoc"), new("toan", "thcs")],
            AllDay(),
            null
        ),
        new(
            Demo("huong.ngo"),
            "Ngô Thanh Hương",
            280_000m,
            TeachingMode.Both,
            "Hà Nội",
            7,
            "Cử nhân Hoá học, 7 năm dạy Hoá THPT và luyện thi đại học khối A, B. Bài tập được phân loại theo mức độ, từ nền tảng đến vận dụng cao.",
            Approved: true,
            [new("hoa-hoc", "thpt"), new("hoa-hoc", "luyen-thi-dai-hoc")],
            Evenings(18, 21, weekendMorning: true),
            null
        ),
        new(
            Demo("khoa.do"),
            "Đỗ Văn Khoa",
            260_000m,
            TeachingMode.Online,
            null,
            5,
            "Giảng viên Sinh học, 5 năm ôn thi tốt nghiệp THPT và luyện thi đại học môn Sinh, chú trọng sơ đồ tư duy để nhớ di truyền và sinh thái lâu hơn.",
            Approved: true,
            [new("sinh-hoc", "thpt"), new("sinh-hoc", "luyen-thi-dai-hoc")],
            Evenings(19, 22, weekendMorning: false),
            null
        ),
        new(
            Demo("duyen.phan"),
            "Phan Mỹ Duyên",
            350_000m,
            TeachingMode.Online,
            null,
            6,
            "TOEIC 950, 6 năm luyện thi TOEIC và tiếng Anh công sở cho người đi làm: mẹo làm bài Part 5, 6, 7 và cách viết email, thuyết trình bằng tiếng Anh.",
            Approved: true,
            [new("toeic", "nguoi-di-lam"), new("tieng-anh", "nguoi-di-lam")],
            Evenings(19, 22, weekendMorning: true),
            null
        ),
        new(
            Demo("giahuy.hoang"),
            "Hoàng Gia Huy",
            450_000m,
            TeachingMode.Online,
            null,
            9,
            "Lập trình viên backend 9 năm kinh nghiệm, dạy C#, Python và tư duy giải thuật cho sinh viên và người đi làm mới bắt đầu, kèm Tin học THPT cho học sinh muốn nền tảng vững.",
            Approved: true,
            [new("lap-trinh", "dai-hoc"), new("lap-trinh", "nguoi-di-lam"), new("tin-hoc", "thpt")],
            Evenings(20, 23, weekendMorning: true),
            null
        ),
        new(
            Demo("tram.ly"),
            "Lý Ngọc Trâm",
            170_000m,
            TeachingMode.Offline,
            "TP. Hồ Chí Minh",
            3,
            "Dạy tiếng Anh cho học sinh tiểu học và THCS với 3 năm kinh nghiệm, dùng trò chơi và hội thoại ngắn, chú trọng phát âm chuẩn và vốn từ theo chương trình trên lớp.",
            Approved: true,
            [new("tieng-anh", "tieu-hoc"), new("tieng-anh", "thcs")],
            Evenings(17, 20, weekendMorning: true),
            null
        ),
        new(
            Demo("chau.trinh"),
            "Trịnh Bảo Châu",
            160_000m,
            TeachingMode.Both,
            "Huế",
            4,
            "Giáo viên Lịch sử và Địa lý THPT, 4 năm kinh nghiệm. Mình kể lịch sử thành chuỗi sự kiện và dùng bản đồ, bản đồ tư duy để học Địa lý nhớ lâu.",
            Approved: true,
            [new("lich-su", "thpt"), new("dia-ly", "thpt")],
            Evenings(18, 21, weekendMorning: true),
            null
        ),
        new(
            Demo("dang.vu"),
            "Vũ Hải Đăng",
            500_000m,
            TeachingMode.Online,
            null,
            10,
            "IELTS 8.5, 10 năm luyện thi, chuyên Writing và Speaking cho học sinh THPT và sinh viên; đã đưa hơn 80 học viên đạt 7.0 trở lên.",
            Approved: true,
            [new("ielts", "thpt"), new("ielts", "dai-hoc")],
            Evenings(20, 23, weekendMorning: true),
            null
        ),
    ];

    /// <summary>
    /// Lịch đặt mẫu, tất cả đã trả qua cổng giả lập (tiền vào escrow): 3 lịch đã hoàn thành có đánh giá và đã giải
    /// ngân (gia sư Lan 2, Quân 1), 1 lịch định kỳ đã xác nhận ở tương lai, 3 lịch chờ xác nhận, 1 lịch hôm qua đang bị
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
        // Trang chủ gia sư Lan không trống: một lịch định kỳ đã xác nhận, buổi đầu NGÀY MAI (Khánh Linh, khác cấp/hình
        // thức với lịch đã học), và một yêu cầu định kỳ đang chờ cô xác nhận (Gia Bảo).
        new(
            Demo("khanhlinh.le"),
            Demo("lan.nguyen"),
            new("toan", "thpt"),
            BookingMode.Online,
            StartDayOffset: 1,
            DurationMinutes: 60,
            Weeks: 2,
            DemoBookingOutcome.Confirmed
        ),
        new(
            Demo("giabao.tran"),
            Demo("lan.nguyen"),
            new("toan", "thpt"),
            BookingMode.Online,
            StartDayOffset: 2,
            DurationMinutes: 60,
            Weeks: 2,
            DemoBookingOutcome.Pending
        ),
        // GĐ8: buổi sắp diễn ra trong ~1 giờ (đã xác nhận) và thêm 3 lịch đã hoàn thành có đánh giá, mỗi cặp học viên-gia sư là duy nhất.
        new(
            Demo("minhanh.nguyen"),
            Demo("huy.bui"),
            new("toan", "thcs"),
            BookingMode.Online,
            StartDayOffset: 0,
            DurationMinutes: 60,
            Weeks: 1,
            DemoBookingOutcome.Confirmed,
            StartInMinutes: 60
        ),
        new(
            Demo("giabao.tran"),
            Demo("huong.ngo"),
            new("hoa-hoc", "thpt"),
            BookingMode.Online,
            StartDayOffset: -9,
            DurationMinutes: 90,
            Weeks: 1,
            DemoBookingOutcome.Completed,
            Rating: 5,
            Comment: "Cô chữa bài tập hữu cơ rất chi tiết, em hiểu cách cân bằng phản ứng hơn nhiều."
        ),
        new(
            Demo("khanhlinh.le"),
            Demo("duyen.phan"),
            new("toeic", "nguoi-di-lam"),
            BookingMode.Online,
            StartDayOffset: -11,
            DurationMinutes: 60,
            Weeks: 1,
            DemoBookingOutcome.Completed,
            Rating: 4,
            Comment: "Chị hướng dẫn mẹo làm Part 5 và 6 rất thực tế, tiếc là buổi hơi ngắn."
        ),
        new(
            Demo("minhanh.nguyen"),
            Demo("khoa.do"),
            new("sinh-hoc", "thpt"),
            BookingMode.Online,
            StartDayOffset: -20,
            DurationMinutes: 60,
            Weeks: 1,
            DemoBookingOutcome.Completed,
            Rating: 3,
            Comment: "Nội dung ổn nhưng thầy giảng hơi nhanh, em mong có thêm bài tập sau buổi học."
        ),
        .. HistoryBookings,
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

    /// <summary>
    /// Bài tập mẫu trên lịch demo có sẵn (học viên + gia sư), đủ ba trạng thái: Open (chưa nộp), Submitted (đã nộp, có điểm
    /// AI sơ bộ), Graded (đã chấm cuối). Hạn nộp tính từ lúc seed (<c>DueInDays</c> ngày sau).
    /// </summary>
    public static IReadOnlyList<DemoAssignmentSeed> Assignments { get; } =
    [
        new(
            Demo("minhanh.nguyen"),
            Demo("phuc.le"),
            "Bài tập về chuyển động thẳng đều",
            "Một xe đi từ A đến B dài 120 km với vận tốc 60 km/h rồi quay về với vận tốc 40 km/h. Tính vận tốc trung bình cả đi lẫn về và vẽ đồ thị (x, t).",
            DueInDays: 5,
            DemoAssignmentOutcome.Open
        ),
        new(
            Demo("giabao.tran"),
            Demo("quan.tran"),
            "Viết đoạn văn IELTS Writing Task 2",
            "Viết một đoạn văn 150 từ về chủ đề: Some people think online learning is better than classroom learning. Do you agree or disagree?",
            DueInDays: 3,
            DemoAssignmentOutcome.Submitted,
            SubmissionText: "I partly agree. Online learning gives students flexibility because they can study at any time and review recorded lessons. However, face-to-face classes help learners ask questions immediately and stay motivated. In my opinion, a combination of both is the best choice.",
            AiScore: 6.5m,
            AiFeedback: "Bài viết nêu rõ quan điểm và có hai luận điểm đối lập. Cần thêm ví dụ cụ thể và mở rộng lập luận cho đủ 150 từ; chú ý dùng từ nối đa dạng hơn."
        ),
        new(
            Demo("minhanh.nguyen"),
            Demo("lan.nguyen"),
            "Ôn tập hàm số bậc hai",
            "Cho hàm số y = x^2 - 4x + 3. Tìm toạ độ đỉnh, trục đối xứng, giao điểm với các trục và vẽ đồ thị.",
            DueInDays: 2,
            DemoAssignmentOutcome.Graded,
            SubmissionText: "Đỉnh I(2; -1), trục đối xứng x = 2. Giao Oy tại (0; 3), giao Ox tại (1; 0) và (3; 0). Em đã vẽ đồ thị đi qua các điểm trên.",
            AiScore: 9m,
            AiFeedback: "Xác định đúng đỉnh, trục đối xứng và các giao điểm. Có thể trình bày thêm bảng biến thiên.",
            FinalScore: 9.5m,
            TutorFeedback: "Em làm rất tốt, chỉ cần bổ sung bảng biến thiên cho đầy đủ."
        ),
    ];

    private static string Demo(string localPart) => $"{localPart}@{DemoEmailDomain}";

    /// <summary>Rảnh mỗi ngày cả ngày 00:00–23:30 (buổi "sắp diễn ra" gần như giờ nào cũng có chỗ, trừ lúc sát nửa đêm).</summary>
    private static List<AvailabilitySeed> AllDay() =>
        Enum.GetValues<DayOfWeek>()
            .Select(d => new AvailabilitySeed(d, new TimeOnly(0, 0), new TimeOnly(23, 30)))
            .ToList();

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
