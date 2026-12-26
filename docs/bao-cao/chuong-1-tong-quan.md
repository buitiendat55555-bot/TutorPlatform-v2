# Chương 1. Tổng quan

## 1.1. Lý do chọn đề tài

Nhu cầu học thêm và học trực tuyến tại Việt Nam tăng nhanh, nhưng việc tìm một gia sư phù hợp vẫn chủ yếu diễn ra qua người quen, nhóm mạng xã hội hoặc các trung tâm. Cách làm này có ba hạn chế: (1) học viên khó so sánh gia sư theo môn, cấp học, học phí và đánh giá thực tế; (2) việc đặt lịch, thu học phí và hoàn tiền thường làm thủ công, thiếu cơ chế bảo vệ cả hai bên; (3) sau buổi học, học viên ít được hỗ trợ ôn tập, trong khi tài liệu buổi học nằm rải rác.

Đề tài này là bản làm lại từ đầu của một đồ án trước đó. Bản cũ là ứng dụng ASP.NET MVC đơn khối: logic nghiệp vụ nằm trong controller, schema bị sửa bằng `ExecuteSqlRaw` lúc khởi động, trợ giảng AI gọi dịch vụ đám mây Groq, và không có API cho ứng dụng di động (ADR 0001, ADR 0012). Bản mới giải quyết ba điểm yếu đó:

- **Kiến trúc**: backend ASP.NET Core 10 theo Clean Architecture, một bộ API dùng chung cho web React và ứng dụng di động Flutter.
- **Trợ giảng AI chạy cục bộ**: mô hình ngôn ngữ chạy trên máy (Ollama), dữ liệu học tập không gửi ra dịch vụ đám mây; có RAG trên tài liệu buổi học kèm trích dẫn nguồn.
- **Thanh toán an toàn cho hai bên**: tiền học phí được giữ trong ví escrow và chỉ giải ngân cho gia sư sau khi buổi học hoàn thành và hết cửa sổ khiếu nại.

## 1.2. Mục tiêu

**Mục tiêu tổng quát.** Xây dựng nền tảng kết nối gia sư và học viên trực tuyến gồm backend API, web, ứng dụng di động và trợ giảng AI chạy cục bộ, chạy được hoàn toàn trên máy cá nhân bằng Docker Compose và có thể triển khai thử bằng các dịch vụ miễn phí.

**Mục tiêu cụ thể.**

1. Quản lý tài khoản ba vai trò (học viên, gia sư, quản trị) với xác thực JWT và refresh token xoay vòng.
2. Hồ sơ gia sư có xác minh; tìm kiếm, lọc, sắp xếp, phân trang; lịch rảnh; đặt lịch đơn lẻ và định kỳ; huỷ theo chính sách; đánh giá sau buổi học.
3. Thanh toán qua VNPay sandbox (kèm cổng giả lập để chạy khi không có tài khoản), ví escrow ghi sổ kép, giải ngân, hoàn tiền, rút tiền và đối soát.
4. Chat 1-1, thông báo, phòng học (WebRTC và bảng trắng) theo thời gian thực qua SignalR.
5. Ứng dụng web React và ứng dụng di động Flutter cho các luồng chính.
6. Trợ giảng AI cục bộ: hỏi đáp streaming với ba chế độ (gợi ý, giải thích, trả lời), RAG có trích dẫn, sinh quiz/flashcard/tóm tắt/kế hoạch học tập, gợi ý gia sư bằng embedding, chuyển giọng nói thành văn bản.
7. Kiểm thử tự động ở ba lớp (unit, integration, E2E) và đo hiệu năng.
8. Các chức năng mở rộng nhóm *Should/Could* làm trong đợt hoàn thiện: đăng nhập Google, gamification (XP, cấp, huy hiệu), bài tập có AI chấm sơ bộ, mã giảm giá, blog công khai, Quiz Battle (đấu trắc nghiệm realtime 1-1).
9. Bảo mật nâng cao: thu hồi access token tức thì khi khoá tài khoản hoặc đặt lại mật khẩu, refresh token qua cookie HttpOnly (tuỳ chọn, mặc định tắt).

## 1.3. Phạm vi và đối tượng sử dụng

Phân loại chức năng theo MoSCoW lấy từ `docs/YEU-CAU.md`. Các chức năng nhóm *Must* đã được cài đặt ở mức demo được. Nhóm *Should* làm gần đủ: phòng học (video, bảng trắng), bài tập (giao, nộp, AI chấm sơ bộ chỉ để tham khảo, gia sư chấm cuối), mã giảm giá và gamification (XP, cấp, huy hiệu). Nhóm *Could* làm hai trong ba mục: blog công khai và Quiz Battle realtime; đa ngôn ngữ chưa làm. Đăng nhập Google có trên web và mobile nhưng chưa thử với Client ID thật. Mục 4.7 nêu đầy đủ các hạn chế.

![Hình 1.1](../screenshots/gamification/thanh-tich-1440-sang.png)
> [Hình 1.1: Trang thành tích của học viên (XP, cấp, huy hiệu), một trong các chức năng mở rộng của đợt hoàn thiện] — tệp: docs/screenshots/gamification/thanh-tich-1440-sang.png

| Tác nhân | Mô tả |
|---|---|
| Khách | Xem trang chủ, tìm và xem hồ sơ gia sư, đăng ký |
| Học viên | Tìm gia sư, đặt lịch, thanh toán, học, chat, đánh giá, dùng trợ giảng AI |
| Gia sư | Hồ sơ và xác minh, lịch rảnh, nhận hoặc từ chối lịch, dạy, rút tiền |
| Quản trị | Duyệt gia sư, quản lý người dùng, xử lý khiếu nại, rút tiền, đối soát |
| Trợ giảng AI | Tác nhân hệ thống chạy cục bộ (Ollama), hỗ trợ học viên và gia sư |

Ngoài phạm vi của đồ án: triển khai thương mại, thanh toán tiền thật, thông báo đẩy FCM, đa ngôn ngữ, và mọi dịch vụ AI đám mây.

## 1.4. Phương pháp thực hiện

- **Phát triển theo giai đoạn** (`docs/ROADMAP.md`): 9 giai đoạn từ khởi tạo (giai đoạn 0) đến hoàn thiện và triển khai (giai đoạn 8). Mỗi giai đoạn có kế hoạch trong `docs/plans/`, tiêu chí xong, và nhật ký kết quả trong `docs/PROGRESS.md`. Tại thời điểm viết (2026-11-23), giai đoạn 0 đến 7 đã hoàn thành; giai đoạn 8 đang thực hiện (đã triển khai thật lên Neon, Render, Cloudflare Pages, còn một số việc dở nêu ở mục 4.7). Sau giai đoạn 8, nhánh `hoan-thien-do-an` bổ sung các chức năng mở rộng ở trên.
- **Ghi quyết định kiến trúc** bằng 18 ADR (`docs/adr/`), mỗi ADR nêu bối cảnh, quyết định và hệ quả.
- **Kiểm thử đi kèm tính năng**: handler có unit test, endpoint có integration test chạy trên PostgreSQL thật (Testcontainers), màn hình quan trọng có widget test hoặc E2E Playwright.
- **Rà soát độc lập**: cuối mỗi giai đoạn chạy rà soát mã (code review) và rà soát bảo mật theo OWASP Top 10; các mục phát hiện và cách sửa được ghi trong `docs/PROGRESS.md`.
- **Đo lường thay vì ước đoán**: chất lượng RAG đo bằng bộ đánh giá `ai/eval`, độ trễ AI đo bằng `ai/scripts/bench-ttft.ps1`, hiệu năng API đo bằng k6 (`perf/`). Báo cáo này chỉ trích các số đó và ghi rõ cấu hình máy đo.
- **Công cụ**: phát triển có hỗ trợ trợ lý lập trình AI (Claude Code) theo quy trình định nghĩa trong `docs/QUY-UOC.md` (trước là `CLAUDE.md`); mọi thay đổi được người thực hiện đồ án xem xét.

## 1.5. Khảo sát các hệ thống tương tự

Các nền tảng kết nối gia sư trực tuyến hiện có (trong nước và quốc tế) thường cung cấp tìm kiếm gia sư, đặt lịch và thanh toán, một số có lớp học video tích hợp. Điểm đề tài này hướng tới khác biệt so với nhóm sản phẩm đó gồm: trợ giảng AI chạy cục bộ có trích dẫn nguồn từ tài liệu của chính buổi học; escrow ghi sổ kép với cửa sổ khiếu nại; và một API duy nhất cho web và mobile.

> **Còn trống, cần bổ sung:** bảng so sánh định lượng với các sản phẩm cụ thể (tên sản phẩm, tính năng, mô hình thu phí, ngày khảo sát, nguồn). Nhóm chưa tiến hành khảo sát trực tiếp nên báo cáo không nêu tên sản phẩm hay số liệu thị trường để tránh nêu thông tin chưa kiểm chứng.

## 1.6. Bố cục báo cáo

- Chương 1: Tổng quan (chương này).
- Chương 2: Cơ sở lý thuyết và công nghệ sử dụng.
- Chương 3: Phân tích và thiết kế hệ thống.
- Chương 4: Cài đặt và kết quả, gồm kiểm thử, đánh giá AI, đo hiệu năng và các hạn chế.
- Kết luận và hướng phát triển; Tài liệu tham khảo; Phụ lục hướng dẫn cài đặt.
