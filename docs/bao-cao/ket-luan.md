# Kết luận và hướng phát triển

## 1. Kết quả đạt được

Đề tài đã xây dựng được một nền tảng kết nối gia sư trực tuyến gồm backend ASP.NET Core 10 theo Clean Architecture, web React, ứng dụng di động Flutter và trợ giảng AI chạy cục bộ. Theo `docs/ROADMAP.md`, các giai đoạn 0 đến 7 đã hoàn thành; giai đoạn 8 (hoàn thiện và triển khai) đang thực hiện: đã triển khai thật lên Neon, Render và Cloudflare Pages nhưng còn VNPay sandbox thật, Cloudflare Tunnel, Brevo, GitHub secrets, APK trên GitHub Releases. Sau đó nhánh `hoan-thien-do-an` bổ sung đăng nhập Google, gamification, bài tập, mã giảm giá, blog và Quiz Battle.

Những kết quả chính, kèm bằng chứng:

- **Luồng nghiệp vụ trọn vẹn**: tìm gia sư, đặt lịch đơn lẻ hoặc định kỳ, thanh toán, gia sư xác nhận, học, đánh giá, giải ngân; được kiểm bằng các bài test luồng (`Phase2FlowTests`, `Phase3FlowTests`, `Phase4FlowTests`) và E2E Playwright cho web.
- **Thanh toán an toàn**: escrow bằng sổ cái ghi sổ kép, IPN idempotent, cổng giả lập chạy cùng handler với VNPay, kiểm toàn vẹn sổ cái; kiểm thử ngẫu nhiên đối chiếu mô hình tiền độc lập (ADR 0006, 0007).
- **Chống đặt trùng lịch ở mức CSDL** bằng exclusion constraint (ADR 0004).
- **Realtime** bằng SignalR theo nguyên tắc lưu trước, phát sau commit; phòng học WebRTC và bảng trắng (ADR 0008, 0009).
- **Trợ giảng AI cục bộ**: bộ đánh giá trên Ollama thật với `qwen2.5:7b-instruct` đạt mọi ngưỡng đã đặt (Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; chống injection 1,00), và có bằng chứng chạy trong mạng Docker không có đường ra Internet (ADR 0013, 0014).
- **Hiệu năng API**: trong thử nghiệm k6 trên máy phát triển (20 VU × 2 phút), mọi endpoint đọc có p95 tối đa 38,4 ms, thấp hơn ngưỡng 300 ms, kể cả khi AI đang sinh.
- **Kiểm thử**: lần chạy toàn nhánh gần nhất (sau khi thêm blog, `docs/BAO-CAO-DEM.md`) gồm backend 1595 unit, 944 integration, 26 eval không cần Ollama, 0 lỗi; web Vitest 535; mobile 689 đạt, 18 bỏ qua (golden gắn nhãn `screenshots`); E2E Playwright 77/77 ở lần chạy trước khi thêm blog. Chưa có lần chạy tổng hợp sau khi thêm Quiz Battle.
- **Chức năng mở rộng**: gamification, bài tập có AI chấm sơ bộ, mã giảm giá với sổ cái `PromotionExpense` (ADR 0016), blog, Quiz Battle (ADR 0018); thu hồi access token tức thì (ADR 0017).
- **Bảo mật**: audit giai đoạn 8 không có mục Nghiêm trọng hay Cao; quét NuGet, npm và pub không thấy lỗ hổng đã biết.
- **Tài liệu**: 18 ADR, bộ sơ đồ (use case, kiến trúc, ERD, sequence, trạng thái, triển khai), kịch bản demo và 35 câu hỏi dự kiến.

## 2. Hạn chế

Báo cáo nêu thẳng các hạn chế (chi tiết ở mục 4.7):

- Mục tiêu token đầu tiên dưới 3 giây **chưa đạt** trên máy đo (GPU 4 GB): 7B nóng p50 9,25 s, 3B nóng p50 3,55 s; chưa có số đo trên GPU 8 GB.
- Chứng minh offline mới ở hai lớp (test tự động; mạng Docker cô lập); **chưa tắt Wi-Fi thật**.
- Triển khai cloud **chưa hoàn tất**: Neon, Render, Cloudflare Pages đã chạy nhưng chưa có bản mới (5 migration mới chưa áp), chưa VNPay sandbox thật, Tunnel, Brevo, APK phát hành. Số hiệu năng chưa đo trên Render Free hay Neon, chưa đo đường ghi và SignalR.
- Ảnh chụp emulator cho màn hình AI trên mobile chưa có (emulator không khởi động được ở giai đoạn 7).
- Thanh toán chưa thử với tài khoản VNPay sandbox thật; video WebRTC chưa kiểm qua NAT/TURN với camera thật; chưa có FCM; đăng nhập Google chưa thử với Client ID thật; chất lượng AI chấm bài chưa có eval; chưa chạy các tính năng mới trên emulator hay thiết bị thật.
- Độ chính xác Whisper với tiếng Việt chưa đo; chưa đo độ phủ mã; bộ eval AI nhỏ nên có nhiễu thống kê.
- Rà soát bảo mật giai đoạn 8: không có mục Nghiêm trọng/Cao, còn 2 Trung bình và 13 Thấp chưa ghi nhận đã sửa; chưa chạy DAST và chưa kiểm trên Render/Neon thật (`docs/security-audit-phase-8.md`).

## 3. Hướng phát triển

1. Hoàn tất giai đoạn 8: triển khai thử bằng dịch vụ miễn phí, đo lại hiệu năng trên môi trường đó, phát hành APK, ký bằng keystore riêng.
2. Đo TTFT trên GPU từ 8 GB; thử giảm số đoạn RAG (`TopK`) và `num_ctx` để giảm thời gian prefill; ghi ADR mới cho mỗi lần đổi mô hình.
3. Làm lớp offline (c) và thu mẫu giọng thật để đo Whisper.
4. Thêm Redis backplane cho SignalR và trạng thái phòng học khi chạy nhiều instance; thêm TURN cho WebRTC.
5. Tích hợp VNPay sandbox thật, hoàn tiền qua API và chi hộ tự động.
6. Thông báo đẩy FCM; mobile đầy đủ cho gia sư và quản trị blog trên mobile; đa ngôn ngữ; mở rộng Quiz Battle nhiều instance (backplane); eval chất lượng cho AI chấm bài; bật chế độ refresh cookie sau khi có domain cùng site.
7. Mở rộng đánh giá AI: tăng cỡ bộ câu hỏi, đo trên nhiều môn, theo dõi chỉ số "có trích dẫn" khi đổi prompt.
