# ADR 0015 — Triển khai bản demo công khai bằng dịch vụ miễn phí

- Trạng thái: Chấp nhận (chưa triển khai thật: chưa có tài khoản/khoá, xem `docs/DEPLOY-CHECKLIST.md`)
- Ngày: 2026-11-12
- Giai đoạn: 8 (Hoàn thiện + triển khai). Bổ sung cho ADR 0012/0014 (AI cục bộ).

## Bối cảnh
Đồ án phải chạy được với chi phí 0 đồng, buổi bảo vệ chạy hoàn toàn trên máy (`docker compose`), còn bản cloud chỉ là bản xem thử công khai. Trợ giảng AI phải chạy cục bộ (Ollama) nên không đưa lên cloud miễn phí được (không GPU, RAM nhỏ).

## Quyết định
| Thành phần | Chọn | Lý do |
|---|---|---|
| CSDL | Neon Free (PostgreSQL + pgvector, không cần thẻ) | Có `vector` >= 0.8 và `btree_gist` (exclusion constraint chống đặt trùng). Không dùng Render Postgres free (tự xoá sau 30 ngày) |
| API + SignalR | Render Free Web Service, build từ `infra/Dockerfile.api` (target `production`), khai báo ở `render.yaml` | Hỗ trợ Docker và WebSocket; dự phòng Azure for Students |
| Web | Cloudflare Pages; `_redirects` (SPA) và `_headers` (CSP, sinh lúc build) | CDN miễn phí, không ngủ. `VITE_API_BASE_URL` bắt buộc ở build production |
| AI | Ollama vẫn chạy trên máy nhà, nối ra qua Cloudflare Tunnel đặt sau Caddy (`infra/tunnel/`) | Giữ nguyên nguyên tắc AI cục bộ; không gửi dữ liệu tới AI cloud |
| Migration | Bundle (`dotnet ef migrations bundle`) chạy từ GitHub Actions bằng chuỗi kết nối direct của Neon; production đặt `Database:MigrateOnStartup=false` | Schema chỉ đổi bằng migration; pooler của Neon không hợp cho migration; không chạy DDL lúc khởi động |
| Dữ liệu khởi đầu | `Seed:Demo=false` trên production; admin đầu tiên tạo bởi bootstrap độc lập (`Seed:AdminEmail` + `Seed:AdminPassword`, idempotent, không ghi mật khẩu vào log) | Không đưa tài khoản demo mật khẩu công khai lên mạng; vẫn có admin để duyệt gia sư |
| Sau proxy | `UseForwardedHeaders` ở đầu pipeline, bật bằng `ForwardedHeaders:Enabled`, `ForwardLimit=1`; `AllowedHosts` cấu hình được | Rate limit theo IP và `vnp_IpAddr` cần IP thật của client |
| APK | GitHub Actions + GitHub Releases, `--obfuscate --split-debug-info`, keystore ngoài repo | Không cần Play Store |

### Đường hầm AI qua Caddy kiểm header
Cloudflare Tunnel không tự xác thực người gọi. Giữa `cloudflared` và Ollama đặt Caddy: yêu cầu header bí mật `X-Tunnel-Key` (sai khoá trả 401; so khớp header của Caddy không phải so sánh hằng thời gian, chấp nhận được vì bí mật dài, ngẫu nhiên, đổi được bất kỳ lúc nào), và chỉ chuyển tiếp các đường dẫn Ollama mà API thực sự gọi (chat, generate, embed, tags, show, version), còn lại trả 403 nên lộ khoá cũng không xoá/tải model được. Backend gửi header qua `AI:EndpointHeaders`; việc dùng endpoint không phải loopback phải bật rõ `AI:AllowRemoteEndpoint=true` (chỉ có trong `render.yaml`). Ollama không bao giờ mở công khai.

## Giới hạn đã biết (nói thẳng khi bảo vệ)
- **Đĩa Render là đĩa tạm**: tệp tải lên (bằng cấp, tệp chat, tài liệu AI) mất khi khởi động lại; chưa có `IFileStorage` bản Cloudinary.
- **Render Free ngủ** sau 15 phút không có request, khởi động nguội khoảng 1 phút. Job nền (nhắc lịch, giải ngân, hết hạn) chỉ chạy khi API thức; logic dựa vào trạng thái trong DB nên chạy bù. Không dùng cron giữ thức.
- **SSE qua proxy có thể bị đệm**: API đã đặt `Cache-Control: no-cache` và `X-Accel-Buffering: no` cho luồng AI, nhưng chưa kiểm trên Render/Cloudflare thật.
- **M2 — `ForwardLimit=1` chưa xác minh**: chưa biết số tầng proxy thật của Render. Nếu sai, mọi người dùng có thể dùng chung một IP và rate limit `Auth` thành dùng chung (kẻ tấn công làm cạn ngân sách đăng nhập của tất cả). Việc kiểm sau lần deploy đầu nằm ở `docs/DEPLOY-CHECKLIST.md`; **kết quả sẽ ghi vào mục "Cập nhật sau triển khai" dưới đây**.
- Trợ giảng AI ngoại tuyến khi máy nhà tắt (circuit breaker, các chức năng khác vẫn chạy); TTFT < 3 s chưa đạt trên máy dev (ADR 0014).
- Realtime (presence, bảng trắng, limiter) trong bộ nhớ: chỉ đúng với 1 instance. Redis backplane là backlog.
- Chưa cài Cloudinary, FCM, Sentry, Google login (không kiểm chứng được khi chưa có tài khoản).
- Chưa thử tài khoản VNPay sandbox thật; chưa thử video qua NAT/TURN với camera thật.

## Hạn mức gói miễn phí
Ngày kiểm hạn mức gói miễn phí: **chưa kiểm lại**. Các con số (Neon 1 GB/project, tự ngủ sau 5 phút; Render 750 giờ/tháng, ngủ sau 15 phút; Cloudflare Pages, GitHub Actions...) lấy từ skill `deploy-mien-phi`, có thể đã đổi. Người triển khai phải đối chiếu trang giá chính thức và ghi ngày kiểm vào đây trước khi dựa vào.

## Hệ quả
- Tích cực: chi phí 0; mọi dịch vụ ngoài sau interface, `docker compose up` vẫn chạy khi không có tài khoản cloud nào; repo ở trạng thái "chỉ còn điền khoá".
- Tiêu cực: bản cloud kém ổn định (ngủ, đĩa tạm, phụ thuộc máy nhà cho AI) nên chỉ là bản xem thử; phải đánh thức `/health` trước khi demo.
- Thay thế đã cân nhắc: Azure for Students (dự phòng, cần xác minh trường); chạy AI trên cloud (trái nguyên tắc cục bộ, không miễn phí).

## Cập nhật sau triển khai
(Chưa có. Điền: ngày kiểm hạn mức, kết quả kiểm M2, SSE có bị đệm không, đường hầm hoạt động.)
