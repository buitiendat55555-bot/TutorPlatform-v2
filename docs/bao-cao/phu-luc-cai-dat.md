# Phụ lục A. Hướng dẫn cài đặt và chạy

Tóm tắt từ `docs/HUONG-DAN-CHAY.md` (bản đầy đủ, gồm cả xử lý sự cố). Mã nguồn: https://github.com/buitiendat55555-bot/TutorPlatform-v2. Mọi lệnh chạy từ gốc kho mã. Không có bí mật thật trong tài liệu: mật khẩu và khoá do người chạy tự sinh ngẫu nhiên.

## A.1. Công cụ cần có

| Công cụ | Phiên bản đã dùng | Dùng cho |
|---|---|---|
| Docker Desktop (Compose v2) | 29 | PostgreSQL + pgvector, Mailpit, chạy test trong container |
| .NET SDK (Software Development Kit) | 10.0.1xx (`global.json`) | backend |
| Node.js | 24 LTS (Long-Term Support) (`web/.nvmrc`) | web |
| Flutter | 3.47 (stable), Android SDK, NDK (Native Development Kit) 30.0.16248370 | mobile |
| Ollama | 0.40.x, cài trực tiếp | trợ giảng AI |

## A.2. Chạy môi trường phát triển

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

## A.3. Chạy trọn bộ trong Docker

```bash
export APP_JWT_KEY="<ngẫu nhiên>" APP_ADMIN_PASSWORD="<...>" APP_DEMO_PASSWORD="<...>"
docker compose -f infra/docker-compose.yml --profile app up -d --build
```

Web ở http://localhost:5173, API ở http://localhost:5080; AI nối tới Ollama của máy qua `host.docker.internal:11434`.

## A.4. Chạy kiểm thử

```bash
backend/scripts/test-in-docker.sh      # backend, trừ nhóm AI; cần thiết khi Windows chặn DLL
backend/scripts/eval-in-docker.sh      # eval AI trên Ollama thật (khoảng 18 phút với 7B)
cd web && npm run lint && npm run test && npx playwright test
cd mobile && flutter analyze && flutter test
```

E2E Playwright cần `web/.env.e2e` sao chép từ `web/.env.e2e.example`.

## A.5. Mobile

Backend chạy bằng `dotnet run --launch-profile http` (nghe 0.0.0.0), đặt `Payments__Simulator__BaseUrl=http://10.0.2.2:5080`; build `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5080` rồi cài lên emulator bằng adb. Chi tiết ở `mobile/README.md`.

## A.6. Script chạy demo cục bộ (quay video)

Một lệnh dựng PostgreSQL, Mailpit, API, web (nginx) trong compose project riêng `tpdemo`, kiểm Ollama và model, seed dữ liệu demo (chi tiết ở `docs/CHAY-DEMO-LOCAL.md`):

```bash
bash infra/scripts/demo-local.sh --pull-models   # lần đầu
bash infra/scripts/demo-local.sh                 # các lần sau; --reset để seed lại, --down để dừng
```

| Đầu ra của script | Trang web cổng 5174 |
|---|---|
| ![](../screenshots/phu-luc/p1-demo-local.png) | ![](../screenshots/phu-luc/p1-web-5174.png) |

> Hình A.1. Đầu ra của infra/scripts/demo-local.sh khi dựng xong (chụp ngày 21/12/2026) và trang chủ web trên cổng 5174. Script chỉ in đường dẫn tới tệp bí mật, không in mật khẩu.

Khi dựng xong, các dịch vụ mở ở:

- web: http://localhost:5174
- API: http://localhost:5081
- Mailpit: http://localhost:8126

Bí mật sinh ngẫu nhiên một lần và lưu ngoài repo (`C:\DoAn\keys\demo-local.env`); thanh toán dùng cổng giả lập. Trên máy GPU 4 GB nên dùng model 3B (xem ADR 0014).

## A.7. Build APK release ký bằng keystore riêng

Keystore nằm ngoài repo; thông tin ký đọc từ tệp env (4 biến `TP_KEYSTORE_FILE`, `TP_KEYSTORE_PASSWORD`, `TP_KEY_ALIAS`, `TP_KEY_PASSWORD`), script không in mật khẩu và không ghi gì vào repo:

```bash
API_BASE_URL=https://<api-cua-ban> GOOGLE_SERVER_CLIENT_ID=<client-id-web-tuy-chon> \
  mobile/scripts/build-release-apk.sh [duong/dan/ra/file.apk]
```

| Kết quả kiểm chữ ký |
|---|
| ![](../screenshots/phu-luc/p2-apksigner.png) |

> Hình A.2. Kết quả apksigner verify -v --print-certs của APK release TutorPlatform.apk (build ngày 24/11/2026), ký bằng keystore riêng của nhóm (`CN=TutorPlatform`), lược đồ chữ ký v2. Chỉ in chứng chỉ công khai, không in mật khẩu.

Trạng thái: keystore đã tạo và kiểm bằng `keytool`; APK trỏ API cloud đã build lại và ký ngày 21/12/2026 (50 MB), chưa thử trên điện thoại thật và chưa phát hành qua GitHub Releases.

## A.8. Chạy offline (chứng minh AI cục bộ)

`infra/docker-compose.offline.yml` dựng PostgreSQL, Ollama và API trong mạng Docker `internal: true`; kịch bản `ai/scripts/offline-smoke.sh` kiểm các bước và lưu nhật ký (mẫu: `docs/screenshots/phase-7/offline-smoke.txt`). Cách làm lớp (c) tắt Wi-Fi thật nằm ở ADR 0014 (chưa thực hiện).

## A.9. Đo hiệu năng

k6 chạy bằng Docker theo `perf/README.md` (compose project riêng `tpperf`, cổng 55080/55432); `node perf/summarize.mjs perf/results/*.json` in bảng p50/p95/p99.

## A.10. Xử lý sự cố thường gặp

- Windows Smart App Control chặn DLL: chạy test và `dotnet ef` trong container SDK.
- Emulator Pixel_8 không boot hoặc `adb` báo `offline` trên máy 16 GB RAM: tắt bớt Ollama/Docker hoặc dùng điện thoại thật.
- `Jwt:SigningKey` chưa đặt: API dừng ngay khi khởi động.
- Dữ liệu demo cũ: `infra/scripts/reset-demo.sh` (gõ `reset` để xác nhận) rồi chạy lại API.
