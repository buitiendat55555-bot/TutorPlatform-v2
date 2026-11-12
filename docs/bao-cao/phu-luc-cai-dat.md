# Phụ lục. Hướng dẫn cài đặt và chạy

Tóm tắt từ `docs/HUONG-DAN-CHAY.md` (bản đầy đủ, gồm cả xử lý sự cố). Mọi lệnh chạy từ gốc kho mã. Không có bí mật thật trong tài liệu: mật khẩu và khoá do người chạy tự sinh ngẫu nhiên.

## A. Công cụ cần có

| Công cụ | Phiên bản đã dùng | Dùng cho |
|---|---|---|
| Docker Desktop (Compose v2) | 29 | PostgreSQL + pgvector, Mailpit, chạy test trong container |
| .NET SDK | 10.0.1xx (`global.json`) | backend |
| Node.js | 24 LTS (`web/.nvmrc`) | web |
| Flutter | 3.47 (stable), Android SDK, NDK 30.0.16248370 | mobile |
| Ollama | 0.40.x, cài trực tiếp | trợ giảng AI |

## B. Chạy môi trường phát triển

```bash
# 1. PostgreSQL 17 + pgvector, Mailpit (UI http://localhost:8025)
docker compose -f infra/docker-compose.yml up -d --wait

# 2. Model AI (máy yếu thêm --small để lấy 3B)
./ai/scripts/pull-models.sh                    # Windows: .\ai\scripts\pull-models.ps1

# 3. Bí mật backend (một lần, lưu ngoài kho bằng user-secrets)
dotnet user-secrets set "Jwt:SigningKey"     "<chuỗi ngẫu nhiên >= 32 byte>" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "Seed:AdminPassword" "<mật khẩu admin>"              --project backend/src/TutorPlatform.Api
dotnet user-secrets set "Seed:DemoPassword"  "<mật khẩu tài khoản demo>"     --project backend/src/TutorPlatform.Api

# 4. Backend: http://localhost:5080, tài liệu API tại /scalar (tự migrate và seed khi dùng profile http)
dotnet run --project backend/src/TutorPlatform.Api

# 5. Web: http://localhost:5173
cd web && npm ci && npm run dev
```

Kiểm tra sống: `curl http://localhost:5080/health`. Chưa có Ollama: đặt `AI__Provider=Fake` trước khi chạy API (câu trả lời giả lập).

## C. Chạy trọn bộ trong Docker

```bash
export APP_JWT_KEY="<ngẫu nhiên>" APP_ADMIN_PASSWORD="<...>" APP_DEMO_PASSWORD="<...>"
docker compose -f infra/docker-compose.yml --profile app up -d --build
```

Web ở http://localhost:5173, API ở http://localhost:5080; AI nối tới Ollama của máy qua `host.docker.internal:11434`.

## D. Chạy kiểm thử

```bash
backend/scripts/test-in-docker.sh      # backend, trừ nhóm AI; cần thiết khi Windows chặn DLL
backend/scripts/eval-in-docker.sh      # eval AI trên Ollama thật (khoảng 18 phút với 7B)
cd web && npm run lint && npm run test && npx playwright test
cd mobile && flutter analyze && flutter test
```

E2E Playwright cần `web/.env.e2e` sao chép từ `web/.env.e2e.example`.

## E. Mobile

Backend chạy bằng `dotnet run --launch-profile http` (nghe 0.0.0.0), đặt `Payments__Simulator__BaseUrl=http://10.0.2.2:5080`; build `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5080` rồi cài lên emulator bằng adb. Chi tiết ở `mobile/README.md`.

## F. Chạy offline (chứng minh AI cục bộ)

`infra/docker-compose.offline.yml` dựng PostgreSQL, Ollama và API trong mạng Docker `internal: true`; kịch bản `ai/scripts/offline-smoke.sh` kiểm các bước và lưu nhật ký (mẫu: `docs/screenshots/phase-7/offline-smoke.txt`). Cách làm lớp (c) tắt Wi-Fi thật nằm ở ADR 0014 (chưa thực hiện).

## G. Đo hiệu năng

k6 chạy bằng Docker theo `perf/README.md` (compose project riêng `tpperf`, cổng 55080/55432); `node perf/summarize.mjs perf/results/*.json` in bảng p50/p95/p99.

## H. Xử lý sự cố thường gặp

- Windows Smart App Control chặn DLL: chạy test và `dotnet ef` trong container SDK.
- Emulator Pixel_8 không boot hoặc `adb` báo `offline` trên máy 16 GB RAM: tắt bớt Ollama/Docker hoặc dùng điện thoại thật.
- `Jwt:SigningKey` chưa đặt: API dừng ngay khi khởi động.
- Dữ liệu demo cũ: `infra/scripts/reset-demo.sh` (gõ `reset` để xác nhận) rồi chạy lại API.
