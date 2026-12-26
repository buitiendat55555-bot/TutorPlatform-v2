# Chương 1. Tổng quan

> Bản nháp, cập nhật đến Đợt 13 (2026-12-12/13), nhánh `feat/lop-hoc-tuong-tac`. Số liệu trích từ `docs/TONG-KET-DO-AN.md`, `docs/BAO-CAO-DOT-*.md`, `docs/PROGRESS.md` và `docs/adr/`. Chỗ ghi **[Nhóm bổ sung]** là thông tin nhóm thực hiện phải tự điền.

## 1.1. Lý do chọn đề tài

Nhu cầu học thêm ở Việt Nam lớn và ngày càng chuyển sang hình thức trực tuyến. Tuy vậy, việc tìm một gia sư phù hợp vẫn chủ yếu dựa vào người quen, nhóm mạng xã hội hoặc trung tâm. Cách làm này có ba hạn chế:

1. Học viên khó so sánh gia sư theo môn, cấp học, học phí và đánh giá thực tế.
2. Đặt lịch, thu học phí và hoàn tiền thường làm thủ công, thiếu cơ chế bảo vệ cả hai bên khi buổi học không diễn ra như cam kết.
3. Trong và sau buổi học, học viên ít được hỗ trợ: không ai ghi lại lời giảng, khó hỏi lại chỗ chưa hiểu, tài liệu nằm rải rác nên khó ôn tập.

Trí tuệ nhân tạo (Artificial Intelligence, AI) tạo sinh (mô hình ngôn ngữ lớn, nhận dạng giọng nói) có thể lấp khoảng trống thứ ba. Nhưng nếu gửi lời giảng, bài làm và câu hỏi của học sinh, trong đó có nhiều em chưa thành niên, ra dịch vụ đám mây nước ngoài thì nảy sinh lo ngại về quyền riêng tư và chi phí. Mô hình mã nguồn mở cỡ nhỏ (3–7 tỉ tham số) nay đã chạy được trên một máy tính cá nhân có bộ xử lý đồ hoạ (Graphics Processing Unit, GPU) phổ thông. Điều đó mở ra hướng **trợ giảng AI chạy cục bộ**: mọi dữ liệu học tập ở lại máy chủ của lớp.

Đề tài là bản **làm lại từ đầu** của một đồ án trước. Bản cũ là ứng dụng ASP.NET MVC (Model–View–Controller) đơn khối, có các nhược điểm sau:

- logic nghiệp vụ nằm trong controller;
- schema cơ sở dữ liệu (CSDL) bị sửa bằng `ExecuteSqlRaw` lúc khởi động;
- trợ giảng AI gọi dịch vụ đám mây Groq;
- không có giao diện lập trình ứng dụng (Application Programming Interface, API) cho ứng dụng di động (ADR 0001, ADR 0012; ADR là bản ghi quyết định kiến trúc – Architecture Decision Record – lưu ở thư mục `docs/adr/`).

Theo góp ý của giảng viên hướng dẫn, phiên bản này giữ web ở mức cơ bản và **tập trung vào ứng dụng di động Flutter và AI cục bộ trong lớp học**.

## 1.2. Mục tiêu

**Mục tiêu tổng quát.** Xây dựng nền tảng kết nối gia sư và học viên trực tuyến gồm:

- backend API;
- ứng dụng di động (trọng tâm);
- web cơ bản;
- trợ giảng AI chạy cục bộ, hỗ trợ ngay trong buổi học.

Toàn bộ chạy được trên một máy cá nhân bằng Docker Compose và triển khai thử được bằng các dịch vụ miễn phí.

**Mục tiêu cụ thể.**

1. Tài khoản ba vai trò (học viên, gia sư, quản trị), xác thực JSON Web Token (JWT; JSON là JavaScript Object Notation) và refresh token xoay vòng, đăng nhập Google.
2. Hồ sơ gia sư có xác minh. Tìm kiếm, lọc, phân trang. Lịch rảnh. Đặt lịch đơn lẻ và định kỳ, chống đặt trùng ngay ở tầng CSDL. Huỷ theo chính sách, đánh giá, nhắc lịch.
3. Thanh toán qua VNPay sandbox, có cổng giả lập khi chưa có tài khoản. Ví escrow ghi sổ kép, giải ngân sau buổi học, hoàn tiền, rút tiền.
4. Thời gian thực qua SignalR: chat, thông báo, bảng trắng. Phòng học video WebRTC (Web Real-Time Communication) 1-1 và **lớp nhóm 1 gia sư + tối đa 4 học viên**.
5. **Công cụ trong lớp học**:
   - đồng hồ giải lao đồng bộ cả lớp;
   - thả cảm xúc và đo mức hiểu bài;
   - chép lời giảng bằng Whisper, nút "Em chưa hiểu";
   - kiểm tra nhanh do AI soạn từ lời giảng, tài liệu hoặc chữ trên bảng trắng, có xếp hạng thời gian thực;
   - tóm tắt buổi học và bài ôn tự động.
6. **Trợ giảng AI cục bộ**:
   - hỏi đáp streaming ba chế độ (gợi ý, giải thích từng bước, trả lời nhanh);
   - truy xuất tăng cường sinh (Retrieval-Augmented Generation, RAG) có trích dẫn;
   - sinh quiz, flashcard, kế hoạch học;
   - gợi ý gia sư bằng embedding;
   - chụp bài tập có gợi ý từng bước, kèm máy tính kiểm lại đáp án;
   - hỏi bằng giọng nói.
7. Hỗ trợ tự học: thẻ ôn theo hệ Leitner, phiên học tập trung 25 phút (cây héo khi rời ứng dụng), điểm kinh nghiệm (Experience Points, XP) và huy hiệu.
8. Kiểm thử tự động ở mọi lớp: unit, integration trên PostgreSQL thật, widget và ảnh golden, kiểm thử đầu cuối (End-to-End, E2E) bằng Playwright cho web, integration test trên máy ảo cho kịch bản demo. Có bộ đánh giá chất lượng AI riêng.

**Ý nghĩa khoa học và thực tiễn.** Về khoa học, đề tài kiểm chứng bằng số đo rằng mô hình ngôn ngữ cỡ nhỏ (3B–7B) chạy cục bộ có thể hỗ trợ dạy học khi kết hợp RAG có trích dẫn và cơ chế để máy tính kiểm phần tính toán thay vì tin mô hình. Về thực tiễn, sản phẩm giúp gia sư dạy nhóm nhỏ trực tuyến có công cụ nắm mức hiểu bài của học viên ngay trong buổi, giúp học viên ôn tập sau buổi học, trong khi dữ liệu học tập không rời khỏi máy chủ của lớp và chi phí hạ tầng bằng 0.

## 1.3. Phạm vi và đối tượng sử dụng

| Tác nhân | Mô tả |
|---|---|
| Khách | Xem trang chủ, tìm và xem hồ sơ gia sư, đăng ký |
| Học viên | Tìm gia sư, đặt lịch, thanh toán, vào lớp, chat, đánh giá, dùng trợ giảng AI, ôn tập |
| Gia sư | Hồ sơ và xác minh, lịch rảnh, nhận hoặc từ chối lịch, dạy (1-1 và nhóm), giao bài, rút tiền |
| Quản trị | Duyệt gia sư, quản lý người dùng, giao dịch, khiếu nại, doanh thu |
| Trợ giảng AI | Tác nhân hệ thống chạy cục bộ (Ollama, Whisper), hỗ trợ học viên và gia sư |

Phân loại chức năng theo MoSCoW lấy từ `docs/YEU-CAU.md`:

- **Must**: đã cài đặt ở mức chạy được và demo được.
- **Should**: phòng học (video, bảng trắng), bài tập (AI chấm sơ bộ, gia sư chấm cuối), mã giảm giá và gamification đều đã làm.
- **Could**: có Quiz Battle và blog công khai; chưa làm đa ngôn ngữ.

**Ngoài phạm vi**:

- vận hành thương mại và thanh toán tiền thật;
- phiên bản iOS, vì không có máy Mac;
- lớp học quá 5 người, vì kiến trúc mesh không mở rộng được (mục 5.2);
- mọi dịch vụ AI đám mây ở chế độ mặc định. Riêng bản demo trên cloud có cờ cấu hình tường minh `AI:Provider=Gemini` (mục 2.5.6, ADR 0021).

## 1.4. Phương pháp thực hiện

- **Phát triển theo giai đoạn và theo đợt.** Có 9 giai đoạn nền tảng (GĐ 0–8, `docs/ROADMAP.md`). Sau đó là 14 đợt cải tiến (Đợt 0–13) trên nhánh `feat/lop-hoc-tuong-tac`, theo góp ý của giảng viên. Mỗi đợt có kế hoạch (`docs/plans/`), tiêu chí xong và báo cáo riêng (`docs/BAO-CAO-DOT-N.md`) ghi trung thực cả phần chưa đạt.
- **Ghi quyết định kiến trúc.** 28 ADR trong `docs/adr/`, mỗi bản nêu bối cảnh, quyết định và hệ quả.
- **Kiểm thử đi kèm tính năng.** Handler có unit test. Endpoint có integration test chạy trên PostgreSQL thật (Testcontainers). Màn hình quan trọng có widget test và ảnh golden. Mỗi lỗi sửa đều có test tái hiện.
- **Đo lường thay vì ước đoán.** Chất lượng AI đo bằng bộ đánh giá `ai/eval` chạy trên Ollama thật. Độ trễ token đầu tiên đo bằng script. Hiệu năng API đo bằng k6. Báo cáo chỉ trích các số đã đo và ghi rõ cấu hình máy đo.
- **Rà soát độc lập.** Cuối mỗi giai đoạn hoặc đợt lớn có rà soát mã và rà soát bảo mật theo OWASP (Open Worldwide Application Security Project) Top 10 (`docs/KIEM-TRA-TOAN-BO.md`).
- **Công cụ.** Phát triển có hỗ trợ của trợ lý lập trình AI (Claude Code), theo quy tắc trong `docs/QUY-UOC.md` (trước là `CLAUDE.md`): không commit bí mật, schema chỉ đổi bằng migration, mỗi tính năng có test. Nhóm thực hiện xem xét mọi thay đổi.

## 1.5. Khảo sát các hệ thống tương tự

Các nền tảng kết nối gia sư trực tuyến hiện có thường cung cấp tìm kiếm gia sư, đặt lịch và thanh toán; một số có lớp học video tích hợp. Đề tài hướng tới các điểm khác biệt sau:

1. Trợ giảng AI **chạy cục bộ**, dùng chính lời giảng và tài liệu của buổi học, có trích dẫn nguồn.
2. Công cụ AI **ngay trong lớp học**: "Em chưa hiểu", kiểm tra nhanh, bài ôn tự động.
3. Gợi ý giải bài có **máy tính kiểm lại** trước khi ghi "đã kiểm".
4. Escrow ghi sổ kép với cửa sổ khiếu nại.
5. Một API dùng chung cho web và ứng dụng di động.

Bảng dưới so sánh bốn sản phẩm hiện có với đề tài, khảo sát ngày 21/12/2026. Bảng chỉ ghi điều mà trang chính thức của sản phẩm nêu rõ. Ô ghi "không nêu" là trang không nói tới, không có nghĩa là sản phẩm không có. Giá ghi theo trang tại ngày khảo sát.

| Sản phẩm | Tìm và đặt gia sư | Lớp học trực tuyến | AI hỗ trợ học | Thu phí |
|---|---|---|---|---|
| Preply [31], [32] | Có: chợ gia sư, đặt buổi học thử 25 hoặc 50 phút, trả định kỳ mỗi 28 ngày trên nền tảng | Có: Preply Classroom | Lesson Insights (nhận xét sau buổi), Daily Exercises; nơi chạy AI: không nêu | Hoa hồng thu từ gia sư: buổi học thử đầu tiên với học viên mới 100%, các buổi sau 18–33% (gia sư mới 33%) |
| Zoom Workplace [39] | Không: công cụ họp trực tuyến | Có: gói Basic miễn phí tối đa 40 phút mỗi cuộc họp, 100 người | Tóm tắt cuộc họp, ghi chú bằng AI (gói Basic: 3 cuộc họp mỗi tháng) | Basic 0 USD; Pro 16,99 USD/người/tháng (trả theo tháng) |
| Photomath [8], [29] | Không | Không | Quét đề bằng camera, lời giải từng bước; gói Plus thêm hướng dẫn hoạt hình bằng AI và gợi ý theo ngữ cảnh | Lời giải từng bước miễn phí; Plus 9,99 USD/tháng, mua trong ứng dụng |
| Khanmigo [15] | Không | Không | Trợ giảng AI dẫn dắt người học tự tìm đáp án, không đưa thẳng đáp án | Miễn phí cho giáo viên; người học, phụ huynh trả theo tháng hoặc năm (chỉ tại Mỹ, trang không nêu giá) |
| **Gia Sư Việt (đề tài)** | Có: tìm theo môn, cấp học, giá, đặt buổi lẻ và định kỳ; ví escrow | Có: WebRTC 1-1 và lớp nhóm, bảng trắng cộng tác | Chạy **cục bộ** (Ollama, Whisper): hỏi đáp có trích dẫn, gợi ý giải bài có máy kiểm lại, công cụ trong lớp học | Đồ án, chưa thu phí; thanh toán qua VNPay sandbox |

Nhận xét: Preply gần đề tài nhất về mô hình chợ gia sư và lớp học riêng, nhưng trang của Preply không nói AI chạy ở đâu. Photomath và Khanmigo là công cụ AI học tập, không kết nối gia sư. Zoom là công cụ họp chung. Theo khảo sát này, điểm khác của đề tài là gộp kết nối gia sư, lớp học và trợ giảng AI chạy ngay trên máy của lớp, kèm cơ chế máy tính kiểm lại đáp án.

Hai nhóm không đưa vào bảng:
- **Nhóm Facebook, Zalo tìm gia sư:** không có trang chính thức mô tả cách vận hành.
- **Google Meet:** không đọc được nguyên văn giới hạn thời gian của gói miễn phí trên trang chính thức.

## 1.6. Cấu trúc đồ án

Ngoài phần mở đầu, tài liệu tham khảo và phụ lục, đồ án gồm năm chương:

- **Chương 1. Tổng quan:** lý do chọn đề tài, mục tiêu, phạm vi, phương pháp và khảo sát các sản phẩm tương tự.
- **Chương 2. Cơ sở lý thuyết và công nghệ:** kiến trúc, xác thực, CSDL và tìm kiếm vector, thời gian thực, mô hình ngôn ngữ, RAG, nhận dạng giọng nói, thanh toán và kiểm thử.
- **Chương 3. Phân tích và thiết kế hệ thống:** tác nhân, yêu cầu, use case, sơ đồ thực thể – liên kết (Entity–Relationship Diagram, ERD), kiến trúc, sơ đồ tuần tự, thiết kế giao diện và bảo mật.
- **Chương 4. Cài đặt và kiểm thử:** màn hình chính, số liệu kiểm thử, đánh giá trợ giảng AI, hiệu năng và tích hợp, triển khai liên tục (Continuous Integration/Continuous Delivery, CI/CD).
- **Chương 5. Kết luận và kiến nghị:** kết quả đạt được, hạn chế và hướng phát triển.
- **Phụ lục A** hướng dẫn cài đặt và chạy hệ thống; **Phụ lục B** chứa các mô tả chi tiết, bảng số liệu và ảnh chụp bổ sung cho Chương 3–4.
