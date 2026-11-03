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
