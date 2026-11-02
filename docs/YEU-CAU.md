# Yêu cầu hệ thống — Nền tảng kết nối gia sư trực tuyến tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ

## 1. Tác nhân
| Tác nhân | Mô tả |
|---|---|
| Khách | Xem trang chủ, tìm/xem hồ sơ gia sư, đăng ký |
| Học viên (Student) | Tìm gia sư, đặt lịch, thanh toán, học, chat, đánh giá, dùng trợ giảng AI |
| Gia sư (Tutor) | Hồ sơ + xác minh, lịch rảnh, nhận/từ chối lịch, dạy, giao bài, rút tiền |
| Quản trị (Admin) | Duyệt gia sư, quản lý người dùng, khiếu nại, doanh thu, kiểm duyệt nội dung, cấu hình AI |
| Trợ giảng AI | Tác nhân hệ thống chạy cục bộ (Ollama), hỗ trợ học viên và gia sư |

## 2. Chức năng (MoSCoW)
### Must
- Đăng ký/đăng nhập (email + mật khẩu, Google), JWT + refresh token, quên mật khẩu qua email.
- Hồ sơ gia sư: môn, cấp học, học phí/giờ, kinh nghiệm, bằng cấp (upload), video giới thiệu; admin duyệt.
- Tìm kiếm gia sư: lọc môn/cấp/giá/đánh giá/hình thức (online/offline)/khu vực; sắp xếp; phân trang.
- Lịch rảnh của gia sư; đặt lịch đơn lẻ và định kỳ; xác nhận/huỷ theo chính sách; nhắc lịch.
- Thanh toán VNPay sandbox; ví escrow; giải ngân sau buổi học; hoàn tiền khi huỷ hợp lệ; gia sư rút tiền.
- Chat realtime 1-1 (văn bản, ảnh, file), thông báo realtime.
- Đánh giá + nhận xét sau buổi học.
- **Ứng dụng di động Flutter** (Android bắt buộc, iOS nếu có máy): đăng nhập, tìm gia sư, đặt lịch, thanh toán, lịch học, chat, thông báo, trợ giảng AI.
- **Trợ giảng AI cục bộ**:
  - Hỏi đáp theo môn học (streaming), giải thích từng bước, không đưa thẳng đáp án khi ở chế độ "gợi ý".
  - RAG trên tài liệu của buổi học/khoá học (PDF, DOCX, ghi chú) có trích dẫn nguồn.
  - Sinh câu hỏi trắc nghiệm, flashcard, tóm tắt buổi học, kế hoạch học tập cá nhân.
  - Gợi ý gia sư phù hợp từ mô tả nhu cầu bằng ngôn ngữ tự nhiên (embedding + lọc).
  - Speech-to-text (Whisper) cho câu hỏi bằng giọng nói.
  - Chạy hoàn toàn offline, không gửi dữ liệu ra ngoài; giới hạn tốc độ; lọc nội dung không phù hợp.
- Trang quản trị: duyệt gia sư, người dùng, giao dịch, khiếu nại, thống kê doanh thu.

### Should
- Phòng học trực tuyến: video call (WebRTC/Jitsi nhúng), bảng trắng cộng tác (SignalR).
- Bài tập: gia sư giao, học viên nộp, AI chấm sơ bộ + gia sư chấm cuối.
- Mã giảm giá, gamification (XP, huy hiệu).

### Could
- Quiz Battle realtime, blog/tài liệu công khai, đa ngôn ngữ.

## 3. Phi chức năng
- Bảo mật: OWASP Top 10, mật khẩu băm (Identity), rate limit, CORS chặt, không commit bí mật, kiểm tra IDOR.
- Hiệu năng: API p95 < 300 ms (trừ AI); AI token đầu tiên < 3 s trên máy có GPU 8 GB hoặc CPU với model 3B.
- Khả năng chạy: `docker compose up` là chạy toàn bộ; seed dữ liệu demo.
- Kiểm thử: unit + integration (backend), widget test (mobile), E2E Playwright (web) cho luồng chính.
- Tài liệu: README, OpenAPI, sơ đồ use case/ERD/kiến trúc/sequence, báo cáo theo biểu mẫu trường.
