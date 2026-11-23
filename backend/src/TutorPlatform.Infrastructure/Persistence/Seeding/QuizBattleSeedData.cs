namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>Một câu hỏi mẫu của ngân hàng Quiz Battle (đáp án đúng đã kiểm tra thủ công).</summary>
public sealed record QuizQuestionSeed(
    string SubjectKey,
    string? GradeLevelKey,
    string Text,
    string[] Options,
    int CorrectIndex,
    string Explanation
);

/// <summary>
/// Ngân hàng câu hỏi Quiz Battle mẫu (kiến thức phổ thông, tiếng Việt). Seed idempotent theo nội dung câu hỏi: chỉ thêm
/// câu chưa có, không sửa câu admin đã chỉnh. Khoá môn khớp slug của <see cref="SeedData.Subjects"/>.
/// </summary>
public static class QuizBattleSeedData
{
    public static IReadOnlyList<QuizQuestionSeed> Questions { get; } =
    [
        // ----- Toán -----
        new(
            "toan",
            null,
            "Giá trị của phép tính 7 × 8 là bao nhiêu?",
            ["54", "56", "58", "64"],
            1,
            "7 × 8 = 56 (bảng cửu chương 7)."
        ),
        new(
            "toan",
            "thcs",
            "Phương trình 2x + 6 = 14 có nghiệm là?",
            ["x = 3", "x = 4", "x = 5", "x = 10"],
            1,
            "2x = 14 − 6 = 8 nên x = 8 : 2 = 4."
        ),
        new(
            "toan",
            "thcs",
            "Diện tích hình tròn bán kính 3 cm (lấy π ≈ 3,14) xấp xỉ bao nhiêu?",
            ["18,84 cm²", "28,26 cm²", "9,42 cm²", "56,52 cm²"],
            1,
            "S = π × r² = 3,14 × 3² = 3,14 × 9 = 28,26 cm²."
        ),
        new(
            "toan",
            "thcs",
            "Tổng ba góc trong một tam giác bằng bao nhiêu độ?",
            ["90 độ", "180 độ", "270 độ", "360 độ"],
            1,
            "Tổng ba góc của một tam giác luôn bằng 180 độ."
        ),
        new(
            "toan",
            "thcs",
            "Căn bậc hai số học của 144 là?",
            ["10", "11", "12", "14"],
            2,
            "12 × 12 = 144 và 12 > 0 nên căn bậc hai số học của 144 là 12."
        ),
        new(
            "toan",
            "thpt",
            "Đạo hàm của hàm số y = x² là?",
            ["x", "2x", "x²/2", "2"],
            1,
            "Theo công thức (xⁿ)′ = n·xⁿ⁻¹ ta có (x²)′ = 2x."
        ),
        new(
            "toan",
            "thcs",
            "Giá trị của biểu thức 3² + 4² là?",
            ["7", "12", "25", "49"],
            2,
            "3² + 4² = 9 + 16 = 25."
        ),
        new(
            "toan",
            "thcs",
            "Số nào sau đây là số nguyên tố?",
            ["21", "27", "29", "33"],
            2,
            "21 = 3 × 7, 27 = 3 × 9 và 33 = 3 × 11 đều là hợp số; 29 chỉ chia hết cho 1 và chính nó."
        ),
        new(
            "toan",
            "thcs",
            "Nghiệm của phương trình x² − 5x + 6 = 0 là?",
            ["x = 1 và x = 6", "x = 2 và x = 3", "x = −2 và x = −3", "x = 5 và x = 6"],
            1,
            "x² − 5x + 6 = (x − 2)(x − 3) = 0 nên x = 2 hoặc x = 3."
        ),
        new(
            "toan",
            "thcs",
            "Tam giác vuông có hai cạnh góc vuông dài 3 cm và 4 cm thì cạnh huyền dài bao nhiêu?",
            ["5 cm", "6 cm", "7 cm", "√7 cm"],
            0,
            "Theo định lí Pi-ta-go: cạnh huyền = √(3² + 4²) = √25 = 5 cm."
        ),
        new(
            "toan",
            "thpt",
            "Giá trị của sin 30° là?",
            ["1/2", "√3/2", "√2/2", "1"],
            0,
            "sin 30° = 1/2 (góc đặc biệt)."
        ),
        // ----- Tiếng Anh -----
        new(
            "tieng-anh",
            null,
            "Choose the correct word: She ___ to school every day.",
            ["go", "goes", "going", "gone"],
            1,
            "Thì hiện tại đơn với chủ ngữ ngôi thứ ba số ít (She) thì động từ thêm -es: goes."
        ),
        new(
            "tieng-anh",
            null,
            "What is the past tense of the verb \"go\"?",
            ["goed", "went", "gone", "going"],
            1,
            "\"Go\" là động từ bất quy tắc: quá khứ đơn là \"went\", quá khứ phân từ là \"gone\"."
        ),
        new(
            "tieng-anh",
            null,
            "Chọn mạo từ đúng: She is ___ honest person.",
            ["a", "an", "the", "không cần mạo từ"],
            1,
            "\"Honest\" bắt đầu bằng âm nguyên âm /ɒ/ (chữ h câm) nên dùng mạo từ \"an\"."
        ),
        new(
            "tieng-anh",
            null,
            "Từ nào sau đây trái nghĩa với \"hot\"?",
            ["cold", "big", "fast", "happy"],
            0,
            "\"Hot\" (nóng) trái nghĩa với \"cold\" (lạnh)."
        ),
        new(
            "tieng-anh",
            null,
            "Choose the correct sentence.",
            [
                "He don't like coffee.",
                "He doesn't like coffee.",
                "He not like coffee.",
                "He doesn't likes coffee.",
            ],
            1,
            "Chủ ngữ ngôi thứ ba số ít dùng \"doesn't\" và động từ giữ nguyên thể: doesn't like."
        ),
        new(
            "tieng-anh",
            null,
            "Choose the correct word: If it rains tomorrow, we ___ at home.",
            ["stay", "stayed", "will stay", "would stay"],
            2,
            "Câu điều kiện loại 1 (khả năng xảy ra ở tương lai): If + hiện tại đơn, S + will + động từ nguyên thể."
        ),
        new(
            "tieng-anh",
            null,
            "Từ \"beautiful\" thuộc loại từ nào?",
            ["Danh từ", "Động từ", "Tính từ", "Trạng từ"],
            2,
            "\"Beautiful\" (đẹp) là tính từ, bổ nghĩa cho danh từ."
        ),
        new(
            "tieng-anh",
            null,
            "Choose the correct preposition: The meeting starts ___ 9 a.m.",
            ["in", "on", "at", "by"],
            2,
            "Dùng \"at\" trước giờ cụ thể: at 9 a.m."
        ),
        new(
            "tieng-anh",
            null,
            "Choose the correct plural form of \"child\".",
            ["childs", "childes", "children", "childrens"],
            2,
            "\"Child\" có dạng số nhiều bất quy tắc là \"children\"."
        ),
        // ----- Vật lý -----
        new(
            "vat-ly",
            "thcs",
            "Đơn vị đo lực trong hệ SI là gì?",
            ["Jun (J)", "Niutơn (N)", "Oát (W)", "Pascal (Pa)"],
            1,
            "Lực được đo bằng niutơn (N); jun là đơn vị công/năng lượng, oát là công suất, pascal là áp suất."
        ),
        new(
            "vat-ly",
            "thpt",
            "Tốc độ ánh sáng trong chân không xấp xỉ bao nhiêu?",
            ["3 × 10⁵ m/s", "3 × 10⁸ m/s", "3 × 10⁶ m/s", "3 × 10¹⁰ m/s"],
            1,
            "Tốc độ ánh sáng trong chân không c ≈ 3 × 10⁸ m/s (khoảng 300 000 km/s)."
        ),
        new(
            "vat-ly",
            "thcs",
            "Công thức tính vận tốc trung bình của vật chuyển động là?",
            ["v = s × t", "v = s / t", "v = t / s", "v = s + t"],
            1,
            "Vận tốc bằng quãng đường chia cho thời gian: v = s / t."
        ),
        new(
            "vat-ly",
            "thcs",
            "Gia tốc rơi tự do gần mặt đất có giá trị xấp xỉ bao nhiêu?",
            ["9,8 m/s²", "98 m/s²", "0,98 m/s²", "1,6 m/s²"],
            0,
            "Gia tốc rơi tự do trên Trái Đất g ≈ 9,8 m/s² (1,6 m/s² là của Mặt Trăng)."
        ),
        new(
            "vat-ly",
            "thcs",
            "Định luật Ôm cho đoạn mạch chỉ có điện trở thuần được viết là?",
            ["I = U × R", "I = U / R", "I = R / U", "U = I / R"],
            1,
            "Cường độ dòng điện tỉ lệ thuận với hiệu điện thế và tỉ lệ nghịch với điện trở: I = U / R."
        ),
        new(
            "vat-ly",
            "thcs",
            "Khi một vật chuyển động thẳng đều thì điều nào sau đây đúng?",
            [
                "Gia tốc của vật khác 0",
                "Vận tốc của vật không đổi",
                "Vận tốc của vật tăng dần đều",
                "Lực tác dụng lên vật luôn tăng",
            ],
            1,
            "Chuyển động thẳng đều có vận tốc không đổi (gia tốc bằng 0)."
        ),
        new(
            "vat-ly",
            "thcs",
            "Đơn vị của công suất trong hệ SI là?",
            ["Jun (J)", "Oát (W)", "Niutơn (N)", "Ampe (A)"],
            1,
            "Công suất được đo bằng oát (W), 1 W = 1 J/s."
        ),
        new(
            "vat-ly",
            "thcs",
            "Hiện tượng nào sau đây là sự khúc xạ ánh sáng?",
            [
                "Bóng của cái cây trên mặt đất",
                "Chiếc đũa trông bị gãy khi nhúng một phần vào nước",
                "Ảnh của em trong gương phẳng",
                "Tia sáng đèn pin truyền thẳng trong không khí",
            ],
            1,
            "Ánh sáng đổi hướng khi đi qua mặt phân cách giữa nước và không khí nên chiếc đũa trông như bị gãy."
        ),
        new(
            "vat-ly",
            "thcs",
            "Nước tinh khiết sôi ở nhiệt độ nào dưới áp suất khí quyển tiêu chuẩn?",
            ["90 °C", "100 °C", "110 °C", "120 °C"],
            1,
            "Ở áp suất khí quyển tiêu chuẩn (1 atm), nước tinh khiết sôi ở 100 °C."
        ),
        // ----- Hoá học -----
        new(
            "hoa-hoc",
            "thcs",
            "Công thức hoá học của nước là?",
            ["CO₂", "H₂O", "O₂", "NaCl"],
            1,
            "Phân tử nước gồm 2 nguyên tử hiđro và 1 nguyên tử oxi: H₂O."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Kí hiệu hoá học của nguyên tố sắt là?",
            ["S", "Si", "Fe", "Sn"],
            2,
            "Sắt có kí hiệu Fe (từ tiếng Latin ferrum); S là lưu huỳnh, Si là silic, Sn là thiếc."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Khí nào chiếm tỉ lệ thể tích lớn nhất trong không khí?",
            ["Oxi", "Nitơ", "Cacbonic", "Argon"],
            1,
            "Không khí chứa khoảng 78% nitơ, 21% oxi và các khí khác."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Nguyên tử khối của cacbon (C) xấp xỉ bằng bao nhiêu?",
            ["6", "12", "14", "16"],
            1,
            "Nguyên tử khối của cacbon là 12 (đvC); 6 là số hiệu nguyên tử, 14 là của nitơ, 16 là của oxi."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Dung dịch có pH nhỏ hơn 7 có tính chất nào?",
            ["Tính axit", "Tính bazơ", "Trung tính", "Tính muối"],
            0,
            "pH < 7 là môi trường axit, pH = 7 là trung tính, pH > 7 là bazơ."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Muối ăn có công thức hoá học là?",
            ["KCl", "NaCl", "CaCl₂", "NaOH"],
            1,
            "Muối ăn là natri clorua, công thức NaCl."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Kim loại nào sau đây ở thể lỏng ở nhiệt độ thường?",
            ["Sắt", "Nhôm", "Thuỷ ngân", "Đồng"],
            2,
            "Thuỷ ngân (Hg) là kim loại duy nhất ở thể lỏng ở điều kiện thường."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Nguyên tử oxi có số hiệu nguyên tử bằng 8. Số proton trong hạt nhân của nó là?",
            ["6", "8", "16", "2"],
            1,
            "Số hiệu nguyên tử bằng số proton nên oxi có 8 proton."
        ),
        new(
            "hoa-hoc",
            "thcs",
            "Phản ứng giữa axit và bazơ tạo ra muối và chất nào?",
            ["Khí hiđro", "Nước", "Khí cacbonic", "Khí oxi"],
            1,
            "Phản ứng trung hoà: axit + bazơ → muối + nước."
        ),
        // ----- Ngữ văn -----
        new(
            "ngu-van",
            "thcs",
            "Tác giả của tác phẩm \"Truyện Kiều\" là ai?",
            ["Nguyễn Trãi", "Nguyễn Du", "Hồ Xuân Hương", "Nguyễn Đình Chiểu"],
            1,
            "\"Truyện Kiều\" (Đoạn trường tân thanh) là kiệt tác của đại thi hào Nguyễn Du."
        ),
        new(
            "ngu-van",
            "thcs",
            "\"Tắt đèn\" là tiểu thuyết của nhà văn nào?",
            ["Ngô Tất Tố", "Nam Cao", "Nguyên Hồng", "Vũ Trọng Phụng"],
            0,
            "\"Tắt đèn\" là tiểu thuyết nổi tiếng của Ngô Tất Tố, viết về chị Dậu."
        ),
        new(
            "ngu-van",
            "thcs",
            "Bài thơ \"Nam quốc sơn hà\" thường được xem là gì của dân tộc ta?",
            [
                "Bản tuyên ngôn độc lập đầu tiên",
                "Bài thơ tình nổi tiếng",
                "Bài vè dân gian",
                "Bản hiệu triệu của vua Quang Trung",
            ],
            0,
            "Bài thơ khẳng định chủ quyền lãnh thổ nên được coi là bản tuyên ngôn độc lập đầu tiên của nước ta."
        ),
        new(
            "ngu-van",
            "thcs",
            "Trong câu \"Mặt trời mọc\", từ \"mọc\" thuộc từ loại nào?",
            ["Danh từ", "Động từ", "Tính từ", "Quan hệ từ"],
            1,
            "\"Mọc\" chỉ hoạt động của sự vật nên là động từ."
        ),
        new(
            "ngu-van",
            "thpt",
            "Tác giả của bài thơ \"Tây Tiến\" là ai?",
            ["Quang Dũng", "Tố Hữu", "Huy Cận", "Xuân Diệu"],
            0,
            "\"Tây Tiến\" là bài thơ nổi tiếng của Quang Dũng, viết năm 1948."
        ),
        new(
            "ngu-van",
            "thcs",
            "\"Lão Hạc\" là truyện ngắn của nhà văn nào?",
            ["Nam Cao", "Nguyên Hồng", "Tô Hoài", "Kim Lân"],
            0,
            "\"Lão Hạc\" là truyện ngắn tiêu biểu của nhà văn hiện thực Nam Cao."
        ),
        new(
            "ngu-van",
            "thcs",
            "Từ nào sau đây là từ láy?",
            ["Xinh đẹp", "Long lanh", "Học sinh", "Sách vở"],
            1,
            "\"Long lanh\" là từ láy (láy phụ âm đầu); các từ còn lại là từ ghép."
        ),
        // ----- Lịch sử -----
        new(
            "lich-su",
            "thcs",
            "Chiến thắng Bạch Đằng năm 938 do ai lãnh đạo?",
            ["Ngô Quyền", "Lê Hoàn", "Trần Hưng Đạo", "Lý Thường Kiệt"],
            0,
            "Ngô Quyền chỉ huy trận Bạch Đằng năm 938, đánh tan quân Nam Hán, mở ra thời kì độc lập lâu dài."
        ),
        new(
            "lich-su",
            "thcs",
            "Chiến dịch Điện Biên Phủ kết thúc thắng lợi vào năm nào?",
            ["1945", "1950", "1954", "1975"],
            2,
            "Chiến dịch Điện Biên Phủ kết thúc ngày 7 tháng 5 năm 1954."
        ),
        new(
            "lich-su",
            "thcs",
            "Ngày 2 tháng 9 năm 1945 diễn ra sự kiện nào?",
            [
                "Chiến thắng Điện Biên Phủ",
                "Chủ tịch Hồ Chí Minh đọc Tuyên ngôn Độc lập",
                "Hiệp định Giơ-ne-vơ được kí kết",
                "Chiến dịch Hồ Chí Minh toàn thắng",
            ],
            1,
            "Ngày 2/9/1945, tại Quảng trường Ba Đình, Chủ tịch Hồ Chí Minh đọc Tuyên ngôn Độc lập, khai sinh nước Việt Nam Dân chủ Cộng hoà."
        ),
        new(
            "lich-su",
            "thcs",
            "Chiến dịch Hồ Chí Minh toàn thắng, thống nhất đất nước vào năm nào?",
            ["1954", "1968", "1973", "1975"],
            3,
            "Chiến dịch Hồ Chí Minh kết thúc ngày 30 tháng 4 năm 1975."
        ),
        new(
            "lich-su",
            "thcs",
            "Triều đại nào đã ba lần đánh thắng quân Mông – Nguyên ở thế kỉ XIII?",
            ["Nhà Lý", "Nhà Trần", "Nhà Hồ", "Nhà Lê sơ"],
            1,
            "Nhà Trần đã ba lần kháng chiến chống quân Mông – Nguyên (1258, 1285, 1287–1288)."
        ),
        // ----- Địa lí -----
        new(
            "dia-ly",
            "thcs",
            "Thủ đô của Việt Nam là thành phố nào?",
            ["Hà Nội", "Huế", "Đà Nẵng", "Thành phố Hồ Chí Minh"],
            0,
            "Hà Nội là thủ đô của nước Cộng hoà xã hội chủ nghĩa Việt Nam."
        ),
        new(
            "dia-ly",
            "thcs",
            "Dãy núi cao nhất Việt Nam là dãy nào?",
            ["Trường Sơn", "Hoàng Liên Sơn", "Bạch Mã", "Tam Đảo"],
            1,
            "Hoàng Liên Sơn có đỉnh Phan-xi-păng cao 3143 m, cao nhất Việt Nam."
        ),
        new(
            "dia-ly",
            "thcs",
            "Đại dương lớn nhất thế giới là?",
            ["Đại Tây Dương", "Ấn Độ Dương", "Thái Bình Dương", "Bắc Băng Dương"],
            2,
            "Thái Bình Dương có diện tích lớn nhất trong bốn đại dương."
        ),
        new(
            "dia-ly",
            "thcs",
            "Việt Nam nằm ở khu vực nào của châu Á?",
            ["Đông Nam Á", "Nam Á", "Tây Á", "Trung Á"],
            0,
            "Việt Nam nằm ở phía đông bán đảo Đông Dương, thuộc khu vực Đông Nam Á."
        ),
        new(
            "dia-ly",
            "thcs",
            "Biển nào nằm ở phía đông của Việt Nam?",
            ["Biển Đông", "Biển Đen", "Biển Đỏ", "Biển Địa Trung Hải"],
            0,
            "Phía đông Việt Nam giáp Biển Đông."
        ),
        // ----- Sinh học -----
        new(
            "sinh-hoc",
            "thcs",
            "Bào quan nào là nơi diễn ra quá trình quang hợp ở tế bào thực vật?",
            ["Ti thể", "Lục lạp", "Ribôxôm", "Nhân tế bào"],
            1,
            "Lục lạp chứa diệp lục, là nơi diễn ra quang hợp."
        ),
        new(
            "sinh-hoc",
            "thcs",
            "Cơ quan nào bơm máu đi khắp cơ thể người?",
            ["Phổi", "Gan", "Tim", "Thận"],
            2,
            "Tim co bóp đẩy máu đi nuôi cơ thể trong hệ tuần hoàn."
        ),
        new(
            "sinh-hoc",
            "thcs",
            "Đơn vị cấu tạo và chức năng cơ bản của cơ thể sống là gì?",
            ["Mô", "Tế bào", "Cơ quan", "Hệ cơ quan"],
            1,
            "Mọi cơ thể sống đều cấu tạo từ tế bào, tế bào là đơn vị cấu tạo và chức năng cơ bản."
        ),
        new(
            "sinh-hoc",
            "thcs",
            "Quá trình quang hợp ở cây xanh thải ra khí nào?",
            ["Cacbonic", "Oxi", "Nitơ", "Hiđro"],
            1,
            "Quang hợp hấp thụ CO₂ và nước, tạo chất hữu cơ và thải ra khí oxi."
        ),
        new(
            "sinh-hoc",
            "thpt",
            "Tế bào sinh dưỡng bình thường của người có bao nhiêu nhiễm sắc thể?",
            ["23", "44", "46", "48"],
            2,
            "Bộ nhiễm sắc thể lưỡng bội của người là 2n = 46 (23 cặp)."
        ),
    ];
}
