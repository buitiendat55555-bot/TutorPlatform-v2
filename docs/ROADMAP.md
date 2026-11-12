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

Ghi chú giai đoạn 8 (trung thực): đã xong mọi phần không cần tài khoản bên ngoài (cấu hình production, `render.yaml`, Dockerfile, bundle migration, CI/CD, `_headers`, tunnel Caddy, audit bảo mật, đo hiệu năng, seed demo, tài liệu, sơ đồ, báo cáo, kịch bản bảo vệ). **Chưa deploy thật** lên Neon/Render/Cloudflare, chưa thử VNPay sandbox thật, chưa ký/phát hành APK, chưa xác minh `ForwardLimit` (M2) và SSE qua proxy thật; hạn mức gói miễn phí chưa kiểm lại. Giai đoạn chuyển sang ☑ khi người dùng hoàn tất `docs/DEPLOY-CHECKLIST.md` và checklist `security-auditor` sạch sau deploy. Chi tiết: `docs/adr/0015-trien-khai-mien-phi.md`, `docs/PROGRESS.md`.
