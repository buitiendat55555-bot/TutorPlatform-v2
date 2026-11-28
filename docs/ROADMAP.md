# Roadmap

Mỗi giai đoạn chạy bằng `/phase <số>`. Claude cập nhật cột Trạng thái khi xong (☐ chưa, ◐ đang làm, ☑ xong).

| # | Giai đoạn | Nội dung chính | Tiêu chí xong | Trạng thái |
|---|---|---|---|---|
| 0 | Khởi tạo | Monorepo, `.gitignore`, `infra/docker-compose.yml` (postgres+pgvector, ollama, mailpit), solution .NET rỗng theo Clean Architecture, Vite React, Flutter app, GitHub Actions CI (build+test 3 phần), README | `docker compose up` chạy; CI xanh | ☑ |
| 1 | Nền backend | Domain entities + ERD, EF Core migrations, seed demo, Identity + JWT + refresh token, phân quyền 3 vai trò, ProblemDetails, OpenAPI/Scalar, logging Serilog | Đăng ký/đăng nhập qua API có test tích hợp | ☑ |
| 2 | Nghiệp vụ gia sư | Hồ sơ gia sư + upload + duyệt, tìm kiếm/lọc, lịch rảnh, đặt lịch (đơn + định kỳ), huỷ, đánh giá, nhắc lịch (background job) | Luồng tìm → đặt → hoàn thành → đánh giá chạy qua API | ☑ |
| 3 | Thanh toán | VNPay sandbox (tạo URL, IPN, return), ví escrow, giải ngân, hoàn tiền, rút tiền, đối soát admin | Test IPN giả lập; số dư ví đúng trong mọi kịch bản | ☑ |
| 4 | Realtime | SignalR: chat 1-1, thông báo, bảng trắng; phòng học video (Jitsi nhúng hoặc WebRTC) | 2 client chat được; thông báo đặt lịch realtime | ☑ |
| 5 | Web React | Trang công khai, học viên, gia sư, admin; client API sinh từ OpenAPI | E2E Playwright cho tìm → đặt → thanh toán | ☑ |
| 6 | Mobile Flutter | Đăng nhập, tìm gia sư, đặt lịch, thanh toán (WebView VNPay), lịch học, chat, thông báo | Chạy trên Android emulator; widget test màn chính | ☑ |
| 7 | Trợ giảng AI cục bộ | Ollama chat streaming, chế độ gợi ý/giải thích, RAG pgvector + trích dẫn, sinh quiz/flashcard/tóm tắt, gợi ý gia sư bằng embedding, Whisper.net STT, giới hạn + kiểm duyệt; tích hợp web + mobile | Hoạt động khi ngắt Internet; bộ câu hỏi đánh giá RAG đạt ngưỡng | ☑ |
| 8 | Hoàn thiện + triển khai | Triển khai miễn phí (Neon, Render, Cloudflare Pages, Cloudflare Tunnel cho Ollama, APK trên GitHub Releases), security audit, hiệu năng, dọn code, seed demo đẹp, tài liệu, sơ đồ, báo cáo + slide bảo vệ | Checklist `security-auditor` sạch; báo cáo đủ chương | ◐ |

Ghi chú giai đoạn 7 (trung thực): tiêu chí ROADMAP đạt qua offline lớp (a) test CI + lớp (b) Docker mạng cô lập và eval đạt mọi ngưỡng với 7B; lớp (c) tắt Wi-Fi thật chưa làm; mục tiêu YEU-CAU TTFT < 3 s chưa đạt trên máy dev GPU 4 GB (7B 9,25 s, 3B 3,55 s). Chi tiết: `docs/adr/0014-model-va-phan-cung.md`, `docs/PROGRESS.md`.

Ghi chú giai đoạn 8 (trung thực, cập nhật 2026-11-22): **đã deploy thật** lên Neon (migration bằng bundle), Render (`tutorplatform-api`) và Cloudflare Pages; đăng nhập admin + 6 tài khoản demo và web chạy được trên cloud. Chưa xong: VNPay sandbox thật (chưa khai IPN, chưa chạy giao dịch), Cloudflare Tunnel (AI ngoại tuyến trên cloud), Brevo (email), GitHub secrets cho `deploy.yml`, phát hành APK qua GitHub Releases, Cloudinary/FCM/Sentry; chưa xác minh `ForwardLimit` (M2) và SSE qua proxy thật. Giai đoạn chuyển sang ☑ khi hoàn tất `docs/DEPLOY-CHECKLIST.md` và checklist `security-auditor` sạch sau deploy. Sau GĐ8 đã thêm: đăng nhập Google, gamification, bài tập, mã giảm giá (xem PROGRESS.md). Chi tiết: `docs/adr/0015-trien-khai-mien-phi.md`, `docs/PROGRESS.md`.

Ghi chú nhánh `feat/lop-hoc-tuong-tac` (2026-11-28, chưa merge): theo góp ý thầy hướng dẫn (web cơ bản, tập trung app Flutter + AI cục bộ). Đợt 0 sửa lỗi hai thiết bị giành video; Đợt 1 thêm đồng hồ giải lao đồng bộ, thả cảm xúc + mức hiểu bài, làm đẹp app (sáng/tối, AI chạy chữ, công thức toán). Chi tiết `docs/BAO-CAO-DOT-1.md`; kế hoạch Đợt 2 (lời giảng Whisper, "Em chưa hiểu", tóm tắt tự động) ở `docs/plans/dot-2-loi-giang-whisper.md`. Đợt 2 đã làm (ADR 0022). **Đợt 3**: lớp học nhóm 1 gia sư + tối đa 4 học viên (WebRTC mesh, lưới video trên app, ADR 0023), LaTeX trong prompt, web tối giản cho gia sư; eval "Em chưa hiểu" 0,78 < 0,80 (chưa đạt). Chi tiết `docs/BAO-CAO-DOT-3.md`.
