using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Đợt 18 — lịch sử học "thật" cho demo: 10 học viên nữa và 42 buổi đã học xong có đánh giá (Toán, Vật lý, Hoá học,
/// tiếng Anh/IELTS/TOEIC, Ngữ văn và vài môn khác). Mỗi buổi một ngày riêng (cách hôm nay 22–61 ngày) nên không trùng
/// giờ của cùng gia sư hay cùng học viên; hai buổi của Minh Anh (Hoá, IELTS) có tóm tắt + thẻ ôn mẫu
/// (<see cref="DemoSeeder"/>, phần Lessons). Thanh toán, giải ngân của các buổi này do SeedLedgerAsync ghi như mọi lịch
/// mẫu ⇒ ví gia sư/học viên có nhiều giao dịch.
/// </summary>
/// <remarks>
/// Hai danh sách là thuộc tính tính lại mỗi lần (<c>=&gt;</c>) vì <see cref="Students"/>/<see cref="Bookings"/> ở tệp kia
/// trải chúng lúc khởi tạo tĩnh — thứ tự khởi tạo trường tĩnh giữa các tệp partial không xác định.
/// </remarks>
public static partial class SeedData
{
    private static List<DemoStudentSeed> HistoryStudents =>
        [
            new(Demo("hoangnam.pham"), "Phạm Hoàng Nam"),
            new(Demo("thuytien.vo"), "Võ Thuỷ Tiên"),
            new(Demo("ducminh.nguyen"), "Nguyễn Đức Minh"),
            new(Demo("baongoc.tran"), "Trần Bảo Ngọc"),
            new(Demo("quanghuy.le"), "Lê Quang Huy"),
            new(Demo("thanhtruc.do"), "Đỗ Thanh Trúc"),
            new(Demo("tuankiet.bui"), "Bùi Tuấn Kiệt"),
            new(Demo("phuongthao.dang"), "Đặng Phương Thảo"),
            new(Demo("minhkhoa.ho"), "Hồ Minh Khoa"),
            new(Demo("haanh.ngo"), "Ngô Hà Anh"),
        ];

    /// <summary>Hai buổi đã xong của Minh Anh có bài ôn mẫu (ngoài buổi Toán của Đợt 8).</summary>
    public static IReadOnlyList<(string TutorEmail, string SubjectSlug)> HistoryLessons { get; } =
    [(Demo("phuc.le"), "hoa-hoc"), (Demo("quan.tran"), "ielts")];

    public static IReadOnlyList<DemoBookingSeed> HistoryBookings
    {
        get
        {
            (
                string Student,
                string Tutor,
                string Subject,
                string Grade,
                BookingMode Mode,
                int Rating,
                string Comment
            )[] rows =
            [
                // Toán
                (
                    "hoangnam.pham",
                    "lan.nguyen",
                    "toan",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Cô Lan dạy hàm số rất có hệ thống, sau một buổi em làm được dạng tìm m mà trước giờ toàn bỏ."
                ),
                (
                    "thuytien.vo",
                    "lan.nguyen",
                    "toan",
                    "thcs",
                    BookingMode.Offline,
                    5,
                    "Con tôi học lớp 9, cô kiên nhẫn chữa từng bài hình, về nhà cháu tự làm được bài tương tự."
                ),
                (
                    "ducminh.nguyen",
                    "lan.nguyen",
                    "toan",
                    "luyen-thi-dai-hoc",
                    BookingMode.Online,
                    4,
                    "Đề luyện sát đề thi thật, cô chỉ mẹo bấm máy tính hay. Chỉ tiếc tối đó mạng nhà em hơi chập chờn."
                ),
                (
                    "baongoc.tran",
                    "lan.nguyen",
                    "toan",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Lần đầu em thấy lượng giác dễ hiểu như vậy, cô vẽ đường tròn lượng giác lên bảng trắng rất rõ."
                ),
                (
                    "quanghuy.le",
                    "huy.bui",
                    "toan",
                    "thcs",
                    BookingMode.Online,
                    5,
                    "Thầy Huy vui tính, giảng phương trình bậc hai bằng ví dụ thực tế nên em nhớ lâu."
                ),
                (
                    "thanhtruc.do",
                    "huy.bui",
                    "toan",
                    "tieu-hoc",
                    BookingMode.Offline,
                    4,
                    "Bé nhà mình lớp 5 hết sợ toán có lời văn. Thầy đến đúng giờ, giao bài về nhà vừa sức."
                ),
                (
                    "tuankiet.bui",
                    "huy.bui",
                    "toan",
                    "thcs",
                    BookingMode.Offline,
                    4,
                    "Thầy chữa bài kỹ, mình chỉ mong thầy gửi thêm tóm tắt sau mỗi buổi để ôn lại."
                ),
                (
                    "phuongthao.dang",
                    "lan.nguyen",
                    "toan",
                    "thcs",
                    BookingMode.Online,
                    5,
                    "Em mất gốc phân thức đại số, cô cho làm lại từ bài dễ nhất. Bài kiểm tra 15 phút vừa rồi em được 8."
                ),
                (
                    "haanh.ngo",
                    "lan.nguyen",
                    "toan",
                    "luyen-thi-dai-hoc",
                    BookingMode.Online,
                    5,
                    "Cô cho bộ đề 8+ và chữa từng câu vận dụng cao, em tự tin hơn hẳn trước kỳ thi."
                ),
                // Vật lý
                (
                    "minhkhoa.ho",
                    "phuc.le",
                    "vat-ly",
                    "thpt",
                    BookingMode.Offline,
                    5,
                    "Thầy Phúc giải thích dao động điều hoà bằng con lắc thật, em hiểu ngay chứ không học thuộc công thức nữa."
                ),
                (
                    "haanh.ngo",
                    "phuc.le",
                    "vat-ly",
                    "thpt",
                    BookingMode.Offline,
                    4,
                    "Phần điện xoay chiều thầy giảng rất chắc, chỉ là bài tập về nhà hơi nhiều so với thời gian của em."
                ),
                (
                    "hoangnam.pham",
                    "phuc.le",
                    "vat-ly",
                    "thpt",
                    BookingMode.Offline,
                    5,
                    "Thầy dạy cách vẽ vectơ lực, giờ em làm bài động lực học nhanh hơn hẳn."
                ),
                (
                    "thanhtruc.do",
                    "phuc.le",
                    "vat-ly",
                    "thpt",
                    BookingMode.Offline,
                    4,
                    "Thầy giảng chậm rãi, hợp với em đang mất gốc. Bài về nhà có đáp án để tự kiểm tra."
                ),
                // Hoá học
                (
                    "baongoc.tran",
                    "phuc.le",
                    "hoa-hoc",
                    "thpt",
                    BookingMode.Offline,
                    4,
                    "Thầy hệ thống lại các loại phản ứng vô cơ gọn gàng, dễ ôn trước bài kiểm tra."
                ),
                (
                    "ducminh.nguyen",
                    "phuc.le",
                    "hoa-hoc",
                    "thpt",
                    BookingMode.Offline,
                    5,
                    "Thầy cho xem thí nghiệm mô phỏng, em nhớ luôn màu của từng kết tủa."
                ),
                (
                    "quanghuy.le",
                    "huong.ngo",
                    "hoa-hoc",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Cô Hương chữa bài este rất chi tiết, có mẹo nhận biết đồng phân em chưa thấy ở đâu."
                ),
                (
                    "thuytien.vo",
                    "huong.ngo",
                    "hoa-hoc",
                    "luyen-thi-dai-hoc",
                    BookingMode.Online,
                    5,
                    "Ôn khối B với cô rất hiệu quả, cô gom các dạng hay sai thành một trang ghi nhớ."
                ),
                (
                    "tuankiet.bui",
                    "huong.ngo",
                    "hoa-hoc",
                    "thpt",
                    BookingMode.Offline,
                    3,
                    "Cô giảng kỹ nhưng hơi nhanh với em, phần cân bằng oxi hoá – khử em vẫn còn lúng túng."
                ),
                (
                    "minhkhoa.ho",
                    "huong.ngo",
                    "hoa-hoc",
                    "luyen-thi-dai-hoc",
                    BookingMode.Online,
                    4,
                    "Nhiều bài tập hay, cô trả lời tin nhắn rất nhanh khi em hỏi bài buổi tối."
                ),
                (
                    "phuongthao.dang",
                    "huong.ngo",
                    "hoa-hoc",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Cô dạy hoá hữu cơ bằng mô hình phân tử, em không còn nhầm các nhóm chức nữa."
                ),
                // Tiếng Anh, IELTS, TOEIC
                (
                    "phuongthao.dang",
                    "quan.tran",
                    "ielts",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Speaking của em từ 5.5 lên 6.5 sau một tháng, thầy sửa từng câu trả lời Part 2."
                ),
                (
                    "haanh.ngo",
                    "quan.tran",
                    "ielts",
                    "nguoi-di-lam",
                    BookingMode.Online,
                    5,
                    "Mình đi làm bận nhưng thầy sắp lịch linh hoạt, Writing Task 1 tiến bộ rõ."
                ),
                (
                    "thanhtruc.do",
                    "quan.tran",
                    "tieng-anh",
                    "nguoi-di-lam",
                    BookingMode.Online,
                    4,
                    "Tiếng Anh công sở rất thực dụng: viết email, họp online. Mong thầy có thêm tài liệu luyện nghe."
                ),
                (
                    "hoangnam.pham",
                    "dang.vu",
                    "ielts",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Thầy Vũ chấm Writing theo đúng bốn tiêu chí, chỉ rõ câu nào mất điểm và vì sao."
                ),
                (
                    "baongoc.tran",
                    "dang.vu",
                    "ielts",
                    "dai-hoc",
                    BookingMode.Online,
                    4,
                    "Buổi học bổ ích, nhiều từ vựng học thuật. Hôm đó thầy vào lớp muộn vài phút."
                ),
                (
                    "ducminh.nguyen",
                    "duyen.phan",
                    "toeic",
                    "nguoi-di-lam",
                    BookingMode.Online,
                    5,
                    "Chị Duyên chỉ cách chia thời gian làm Reading, mình thi thử tăng 120 điểm."
                ),
                (
                    "minhkhoa.ho",
                    "duyen.phan",
                    "tieng-anh",
                    "nguoi-di-lam",
                    BookingMode.Online,
                    4,
                    "Lớp giao tiếp thoải mái, chị sửa phát âm nhẹ nhàng nên mình không ngại nói."
                ),
                (
                    "thuytien.vo",
                    "tram.ly",
                    "tieng-anh",
                    "tieu-hoc",
                    BookingMode.Offline,
                    5,
                    "Cô Trâm dạy bé qua bài hát và trò chơi, bé lớp 3 nhà mình cứ mong đến buổi học."
                ),
                (
                    "haanh.ngo",
                    "tram.ly",
                    "tieng-anh",
                    "tieu-hoc",
                    BookingMode.Offline,
                    4,
                    "Con mình nhớ từ vựng tốt hơn nhờ thẻ hình của cô. Cô đến sớm 5 phút để chuẩn bị."
                ),
                (
                    "quanghuy.le",
                    "tram.ly",
                    "tieng-anh",
                    "thcs",
                    BookingMode.Offline,
                    5,
                    "Cô Trâm ôn thì hiện tại hoàn thành rất dễ hiểu, có sơ đồ so sánh các thì."
                ),
                (
                    "tuankiet.bui",
                    "tram.ly",
                    "tieng-anh",
                    "thcs",
                    BookingMode.Offline,
                    4,
                    "Cô dạy chắc ngữ pháp, em chỉ muốn được luyện nói nhiều hơn một chút."
                ),
                // Ngữ văn
                (
                    "phuongthao.dang",
                    "ha.pham",
                    "ngu-van",
                    "thcs",
                    BookingMode.Online,
                    5,
                    "Cô Hà hướng dẫn lập dàn ý nghị luận xã hội, bài viết của em có bố cục rõ ràng hơn."
                ),
                (
                    "hoangnam.pham",
                    "ha.pham",
                    "ngu-van",
                    "thcs",
                    BookingMode.Offline,
                    5,
                    "Cô phân tích \"Chiếc lược ngà\" rất cảm xúc, đoạn cảm nhận em viết sau buổi được cô khen."
                ),
                (
                    "thanhtruc.do",
                    "ha.pham",
                    "ngu-van",
                    "tieu-hoc",
                    BookingMode.Online,
                    5,
                    "Bé lớp 4 đã biết viết đoạn văn tả cây có mở bài, thân bài, kết bài. Cảm ơn cô!"
                ),
                (
                    "ducminh.nguyen",
                    "ha.pham",
                    "ngu-van",
                    "thcs",
                    BookingMode.Online,
                    4,
                    "Cô chữa lỗi diễn đạt rất kỹ, bài nào cũng có lời phê như trên lớp."
                ),
                (
                    "baongoc.tran",
                    "ha.pham",
                    "ngu-van",
                    "tieu-hoc",
                    BookingMode.Offline,
                    3,
                    "Nội dung tốt nhưng giờ học buổi tối hơi muộn với bé, mong cô mở thêm khung giờ chiều."
                ),
                // Môn khác
                (
                    "quanghuy.le",
                    "khoa.do",
                    "sinh-hoc",
                    "thpt",
                    BookingMode.Online,
                    4,
                    "Thầy Khoa vẽ sơ đồ di truyền rất dễ theo dõi, bài tập phả hệ giờ em làm được rồi."
                ),
                (
                    "minhkhoa.ho",
                    "chau.trinh",
                    "lich-su",
                    "thpt",
                    BookingMode.Offline,
                    5,
                    "Cô Châu kể lịch sử như kể chuyện, em nhớ mốc thời gian nhờ dòng thời gian cô vẽ."
                ),
                (
                    "thuytien.vo",
                    "giahuy.hoang",
                    "tin-hoc",
                    "thpt",
                    BookingMode.Online,
                    5,
                    "Anh Huy hướng dẫn Python cho đội tuyển Tin, giải thích thuật toán sắp xếp rất trực quan."
                ),
                (
                    "tuankiet.bui",
                    "giahuy.hoang",
                    "lap-trinh",
                    "dai-hoc",
                    BookingMode.Online,
                    4,
                    "Học cấu trúc dữ liệu với anh Gia Huy rất thực tế, làm bài lab ngay trong buổi."
                ),
            ];

            var bookings = rows.Select(
                    (r, i) =>
                        new DemoBookingSeed(
                            Demo(r.Student),
                            Demo(r.Tutor),
                            new(r.Subject, r.Grade),
                            r.Mode,
                            StartDayOffset: -22 - i,
                            DurationMinutes: 90,
                            Weeks: 1,
                            DemoBookingOutcome.Completed,
                            r.Rating,
                            r.Comment
                        )
                )
                .ToList();

            // Hai buổi của Minh Anh có bài ôn mẫu (HistoryLessons); ngày không trùng lịch có sẵn của cô/thầy và của em.
            bookings.Add(
                new(
                    Demo("minhanh.nguyen"),
                    Demo("phuc.le"),
                    new("hoa-hoc", "thpt"),
                    BookingMode.Offline,
                    StartDayOffset: -13,
                    DurationMinutes: 90,
                    Weeks: 1,
                    DemoBookingOutcome.Completed,
                    Rating: 5,
                    Comment: "Thầy ôn cân bằng phản ứng oxi hoá – khử rất kỹ, làm thêm bài ôn sau buổi nên em nhớ lâu."
                )
            );
            bookings.Add(
                new(
                    Demo("minhanh.nguyen"),
                    Demo("quan.tran"),
                    new("ielts", "thpt"),
                    BookingMode.Online,
                    StartDayOffset: -7,
                    DurationMinutes: 90,
                    Weeks: 1,
                    DemoBookingOutcome.Completed,
                    Rating: 4,
                    Comment: "Thầy sửa Writing Task 2 rất kỹ, chỉ cách mở bài gọn. Em mong buổi sau luyện thêm Speaking."
                )
            );
            return bookings;
        }
    }
}
