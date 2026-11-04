# TutorPlatform

[![CI](https://github.com/buitiendat55555-bot/TutorPlatform-v2/actions/workflows/ci.yml/badge.svg)](https://github.com/buitiendat55555-bot/TutorPlatform-v2/actions/workflows/ci.yml)

Nền tảng kết nối gia sư trực tuyến, kèm ứng dụng di động và trợ giảng AI chạy cục bộ (Ollama), không gửi dữ liệu học tập ra ngoài. Đồ án chuyên ngành.

- Yêu cầu: [docs/YEU-CAU.md](docs/YEU-CAU.md)
- Lộ trình và trạng thái: [docs/ROADMAP.md](docs/ROADMAP.md)
- Quyết định kiến trúc: [docs/adr/](docs/adr/)

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `backend/` | ASP.NET Core 10 Web API theo Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) và test |
| `web/` | React 19 + TypeScript + Vite + Tailwind CSS v4 |
| `mobile/` | Ứng dụng Flutter (Android, iOS) |
| `ai/` | Script tải model Ollama, prompt, dữ liệu mẫu cho RAG |
| `infra/` | Docker Compose: PostgreSQL 17 + pgvector, Mailpit, Ollama (tuỳ chọn) |
| `docs/` | Yêu cầu, lộ trình, kế hoạch, ADR, báo cáo |

## Cài đặt cần có

| Công cụ | Phiên bản đã dùng |
|---|---|
| Docker Desktop (Compose v2) | 29 |
| .NET SDK | 10.0.1xx |
| Node.js | 24 LTS (≥ 22) |
| Flutter | 3.47 (stable) + Android SDK |
| Ollama | Cài trực tiếp trên máy (khuyến nghị) hoặc chạy bằng Docker |

## Chạy nhanh

Mọi lệnh chạy từ gốc repo.

```bash
# 1. Hạ tầng: PostgreSQL + pgvector (5432), Mailpit (SMTP 1025, giao diện http://localhost:8025)
docker compose -f infra/docker-compose.yml up -d --wait
#    Máy chưa cài Ollama: thêm --profile ollama (có GPU NVIDIA: thêm -f infra/docker-compose.gpu.yml)

# 2. Model AI (qwen2.5:7b-instruct + nomic-embed-text; máy yếu dùng --small để lấy bản 3B)
./ai/scripts/pull-models.sh          # Windows PowerShell: .\ai\scripts\pull-models.ps1

# 3. Backend: http://localhost:5080  (kiểm tra: curl http://localhost:5080/health)
#    Lần đầu: đặt khoá ký JWT (xem mục "Bí mật của backend" bên dưới), nếu không API không khởi động.
dotnet run --project backend/src/TutorPlatform.Api

# 4. Web: http://localhost:5173
cd web && npm ci && npm run dev

# 5. Mobile (Android emulator gọi máy chủ qua 10.0.2.2)
cd mobile && flutter pub get && flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5080
```

Không cần file `.env` để chạy với giá trị mặc định. Muốn đổi mật khẩu hay cổng: sao chép `.env.example` thành `.env` (không commit), rồi thêm `--env-file .env` vào lệnh `docker compose`. Bí mật của backend lưu bằng `dotnet user-secrets`, không ghi vào `appsettings.json`.

### Bí mật của backend

`Jwt:SigningKey` (khoá ký access token, ≥ 32 byte) để trống trong `appsettings.json`; thiếu hoặc quá ngắn thì API dừng ngay khi khởi động. Trên máy dev, sinh một khoá ngẫu nhiên riêng và lưu bằng user-secrets (nằm ngoài repo, chỉ đọc ở môi trường Development):

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 48)" --project backend/src/TutorPlatform.Api
dotnet user-secrets list --project backend/src/TutorPlatform.Api   # kiểm tra (đừng chia sẻ giá trị)
```

Môi trường khác (Docker, Render) đặt bằng biến môi trường `Jwt__SigningKey`. Email xác nhận tài khoản gửi qua SMTP Mailpit (`localhost:1025`), xem hộp thư tại http://localhost:8025.

### Seed dữ liệu

Mỗi lần khởi động, sau bước migrate (nếu `Database:MigrateOnStartup=true`), API chạy seed. Seed không trùng lặp: chạy lại không tạo thêm bản ghi.

| Cờ | Mặc định | Nội dung |
|---|---|---|
| `Seed:ReferenceData` | `true` (cả production) | 3 vai trò, 12 môn học, 6 cấp học |
| `Seed:Demo` | `false`; profile `http` trong `launchSettings.json` bật `true` | 1 admin, 3 học viên, 6 gia sư (4 đã duyệt, 2 chờ duyệt), mọi tài khoản đã xác nhận email |

Tài khoản demo không có mật khẩu mặc định. Trước lần chạy đầu, đặt mật khẩu ngẫu nhiên bằng user-secrets (≥ 8 ký tự, có chữ và số). Thiếu mật khẩu thì API ghi cảnh báo và bỏ qua phần demo tương ứng:

```bash
dotnet user-secrets set "Seed:AdminPassword" "$(openssl rand -base64 18)" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "Seed:DemoPassword"  "$(openssl rand -base64 18)" --project backend/src/TutorPlatform.Api
dotnet user-secrets list --project backend/src/TutorPlatform.Api   # xem lại mật khẩu để đăng nhập
```

| Vai trò | Email | Ghi chú |
|---|---|---|
| Admin | `admin@tutorplatform.local` (đổi bằng `Seed:AdminEmail`) | mật khẩu `Seed:AdminPassword` |
| Học viên | `minhanh.nguyen@`, `giabao.tran@`, `khanhlinh.le@demo.tutorplatform.local` | mật khẩu `Seed:DemoPassword` |
| Gia sư đã duyệt | `lan.nguyen@` (Toán, Hà Nội), `quan.tran@` (IELTS, online), `phuc.le@` (Lý/Hoá, TP. Hồ Chí Minh), `ha.pham@` (Ngữ văn, Đà Nẵng) `demo.tutorplatform.local` | mật khẩu `Seed:DemoPassword` |
| Gia sư chờ duyệt | `ducanh.vo@` (Lập trình), `mai.dang@` (Tiếng Anh tiểu học) `demo.tutorplatform.local` | mật khẩu `Seed:DemoPassword` |

Nếu một email demo đã thuộc tài khoản có vai trò khác (ví dụ ai đó tự đăng ký `admin@tutorplatform.local` làm học viên), seed bỏ qua email đó và không cấp thêm vai trò. Nếu CSDL chưa có bảng (chưa migrate), API ghi lỗi Critical rồi dừng.

### API hiện có

Tài liệu đầy đủ và gọi thử trực tiếp tại http://localhost:5080/scalar (chỉ ở Development). Lỗi luôn trả `application/problem+json` có `code` (mã ổn định để client xử lý, vd. `auth.invalid_credentials`), `detail` (tiếng Việt) và `traceId`; lỗi validate có thêm `errors` theo tên trường camelCase.

| Method | Route | Quyền |
|---|---|---|
| POST | `/api/auth/register` | ẩn danh — 201, gửi mail xác nhận, **không** trả token |
| POST | `/api/auth/confirm-email` | ẩn danh — `{ userId, token, password }` (phải nhập mật khẩu đã đăng ký) |
| POST | `/api/auth/resend-confirmation`, `/forgot-password` | ẩn danh — luôn 202 |
| POST | `/api/auth/reset-password` | ẩn danh — link trong mail, hạn 1 giờ |
| POST | `/api/auth/login`, `/refresh`, `/google` | ẩn danh — trả access token (15 phút) + refresh token (7 ngày, xoay vòng) |
| POST | `/api/auth/logout` | đã đăng nhập |
| GET | `/api/users/me` | đã đăng nhập |
| GET | `/api/admin/users?page=&pageSize=&search=&role=` | Admin |
| POST | `/api/admin/users/{id}/lock`, `/unlock` | Admin |

Nhóm `/api/auth` giới hạn 10 request/phút/IP (`RateLimiting:Auth`). Đăng nhập Google tắt cho tới khi đặt `Auth:Google:ClientIds:0` bằng user-secrets. Thiết kế xác thực và các rủi ro chấp nhận: [ADR 0002](docs/adr/0002-xac-thuc-jwt-refresh-token.md); cấu trúc use case: [ADR 0003](docs/adr/0003-cqrs-mediator-result.md); sơ đồ CSDL: [docs/erd.md](docs/erd.md).

Thử nhanh luồng đăng ký: gọi `register` trong Scalar → mở Mailpit (http://localhost:8025) lấy `userId` và `token` từ link → gọi `confirm-email` kèm mật khẩu → `login` → bấm *Authorize* trong Scalar, dán `accessToken` → gọi `GET /api/users/me`.

## Kiểm thử

```bash
dotnet test backend/TutorPlatform.slnx --filter "Category!=AI"
cd web && npm run lint && npm run test -- --run
cd mobile && flutter analyze && flutter test
```

Test tích hợp backend dùng Testcontainers (PostgreSQL + pgvector) nên cần Docker đang chạy.

CI (GitHub Actions, `.github/workflows/ci.yml`) chạy các bước trên cho cả ba phần, kèm kiểm tra định dạng (CSharpier, Prettier, `dart format`) và cú pháp Docker Compose.

### Lưu ý trên Windows
- **Smart App Control / App Control for Business** có thể chặn nạp DLL vừa build. Khi đó test báo lỗi `FileLoadException ... An Application Control policy has blocked this file`. Lỗi này do chính sách máy, không phải do code. Có hai cách:
  - tắt Smart App Control, hoặc đặt repo trong Dev Drive;
  - chạy test backend trong container Linux, giống CI (cần Docker Desktop; Testcontainers trong container tạo PostgreSQL "anh em" qua `/var/run/docker.sock`, gói NuGet được cache trong volume `tutorplatform-nuget`):
    ```bash
    backend/scripts/test-in-docker.sh                                          # mọi test trừ Category=AI
    backend/scripts/test-in-docker.sh --filter "FullyQualifiedName~Migration"  # tham số truyền tiếp cho dotnet test
    ```
- Phiên bản Node của web ghi trong `web/.nvmrc` (24). Dùng `nvm use` để chạy đúng phiên bản như CI.
