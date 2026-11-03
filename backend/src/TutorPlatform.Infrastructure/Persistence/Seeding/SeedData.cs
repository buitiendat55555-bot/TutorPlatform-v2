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
    IReadOnlyList<TeachingSeed> Teaches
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
            [new("toan", "thcs"), new("toan", "thpt"), new("toan", "luyen-thi-dai-hoc")]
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
            [new("ielts", "thpt"), new("ielts", "nguoi-di-lam"), new("tieng-anh", "nguoi-di-lam")]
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
            [new("vat-ly", "thpt"), new("hoa-hoc", "thpt")]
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
            [new("ngu-van", "tieu-hoc"), new("ngu-van", "thcs")]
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
            [new("lap-trinh", "dai-hoc"), new("lap-trinh", "nguoi-di-lam")]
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
            [new("tieng-anh", "tieu-hoc")]
        ),
    ];

    private static string Demo(string localPart) => $"{localPart}@{DemoEmailDomain}";
}
