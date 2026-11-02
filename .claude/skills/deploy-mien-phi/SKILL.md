---
name: deploy-mien-phi
description: Triển khai TutorPlatform lên các dịch vụ miễn phí (Neon, Render, Cloudflare Pages, Cloudflare Tunnel cho Ollama, Cloudinary, Brevo, FCM, GitHub Releases). Dùng khi được yêu cầu deploy, cấu hình môi trường production, hoặc chuẩn bị demo.
---
# Triển khai miễn phí

Nguyên tắc: buổi bảo vệ chạy **hoàn toàn trên máy** bằng `docker compose` (ổn định, chứng minh AI cục bộ, không phụ thuộc mạng). Bản cloud là bản demo công khai, phụ.

## 1. CSDL — Neon Free
- Tạo project vùng Singapore (gần VN nhất). Bật extension: migration đã có `HasPostgresExtension("vector")`.
- Lấy connection string dạng pooled, thêm `SSL Mode=Require`. Đặt vào biến môi trường `ConnectionStrings__DefaultConnection` trên Render (không commit).
- Giới hạn: 1 GB/project, compute tự ngủ sau 5 phút không dùng → truy vấn đầu tiên chậm vài giây. Chạy migration bằng `dotnet ef migrations bundle` trong CI hoặc lúc khởi động với cờ `Database:MigrateOnStartup=true`.
- Không dùng Render Postgres free (tự xoá sau 30 ngày).

## 2. Backend — Render Free Web Service
- Deploy từ `backend/Dockerfile` (multi-stage, `mcr.microsoft.com/dotnet/aspnet:10.0`, lắng nghe `PORT` do Render cấp).
- Render free ngủ sau 15 phút không có request, khởi động lại mất ~1 phút; 750 giờ/tháng. Trước buổi demo, mở `/health` để đánh thức.
- WebSocket (SignalR) được hỗ trợ. Bật CORS cho domain Cloudflare Pages.
- Dự phòng: Azure for Students (100 USD, 12 tháng, xác minh bằng email trường) → App Service Linux.

## 3. Web — Cloudflare Pages
- Build `npm run build`, thư mục `web/dist`, biến `VITE_API_BASE_URL`. SPA fallback: file `web/public/_redirects` với `/* /index.html 200`.

## 4. AI cục bộ cho bản cloud — Cloudflare Tunnel
- Ollama chạy trên laptop. `cloudflared tunnel --url http://localhost:11434` (tunnel nhanh) hoặc tunnel có tên + domain.
- Bảo vệ: đặt Cloudflare Access service token hoặc header bí mật kiểm tra ở reverse proxy; backend gửi header đó (`AI:ApiKeyHeader`). Không để Ollama mở công khai.
- Backend cấu hình `AI:Endpoint=https://<tunnel>`. Khi laptop tắt, API trả thông báo "Trợ giảng AI đang ngoại tuyến" (circuit breaker), các chức năng khác vẫn chạy.

## 5. Dịch vụ phụ
- Cloudinary Free cho ảnh/âm thanh/tài liệu (cài `IFileStorage` bản Cloudinary; dev dùng ổ đĩa).
- Brevo Free cho email (dev: Mailpit).
- Firebase Cloud Messaging cho push trên Android (file `google-services.json` không commit; CI lấy từ GitHub Secrets).
- Sentry Developer plan cho backend + Flutter.

## 6. Mobile
- `flutter build apk --release --dart-define=API_BASE_URL=https://<render-app>.onrender.com`, ký bằng keystore lưu ngoài repo, GitHub Actions đính APK vào GitHub Releases.

## 7. CI/CD — GitHub Actions
- Workflow `ci.yml`: build + test 3 phần trên mỗi PR. Workflow `deploy.yml` khi push `main`: gọi Render deploy hook, Cloudflare Pages tự build, chạy migration bundle lên Neon.
- Bí mật chỉ ở GitHub Secrets / dashboard của từng dịch vụ.

Hạn mức gói miễn phí thay đổi thường xuyên: kiểm tra trang giá chính thức trước khi triển khai và ghi lại ngày kiểm tra trong docs/adr.
