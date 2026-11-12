# Hướng dẫn chạy TutorPlatform

Tài liệu này gom mọi cách chạy dự án trên máy: dev thường ngày, trọn bộ bằng Docker Compose, chạy offline, build APK và xử lý sự cố. Phần cấu hình chi tiết từng API nằm ở [../README.md](../README.md). Mọi lệnh chạy từ **gốc repo** trừ khi ghi khác. Không có bí mật thật trong tài liệu này: mọi mật khẩu/khoá dưới đây là cách sinh giá trị ngẫu nhiên cho máy của bạn.

## 1. Công cụ cần có

| Công cụ | Phiên bản đã dùng | Dùng cho |
|---|---|---|
| Docker Desktop (Compose v2) | 29 | PostgreSQL + pgvector, Mailpit, chạy test trong container |
| .NET SDK | 10.0.1xx (`global.json`) | backend |
| Node.js | 24 LTS (`web/.nvmrc`) | web |
| Flutter | 3.47 (stable), Android SDK, NDK `30.0.16248370` | mobile |
| Ollama | 0.40.x cài trực tiếp | trợ giảng AI |

## 2. Chạy dev (cách nhanh nhất)

```bash
# 1. PostgreSQL 17 + pgvector (127.0.0.1:5432), Mailpit (SMTP 1025, UI http://localhost:8025)
docker compose -f infra/docker-compose.yml up -d --wait

# 2. Model AI (cần Ollama đã cài; máy yếu thêm --small để lấy 3B)
./ai/scripts/pull-models.sh                    # Windows: .\ai\scripts\pull-models.ps1

# 3. Bí mật backend, chỉ làm một lần (lưu ngoài repo bằng user-secrets)
dotnet user-secrets set "Jwt:SigningKey"      "$(openssl rand -base64 48)" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "Seed:AdminPassword"  "$(openssl rand -base64 18)" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "Seed:DemoPassword"   "$(openssl rand -base64 18)" --project backend/src/TutorPlatform.Api
dotnet user-secrets list --project backend/src/TutorPlatform.Api   # xem lại mật khẩu để đăng nhập

# 4. Backend (profile http tự migrate + seed demo): http://localhost:5080, tài liệu API /scalar
dotnet run --project backend/src/TutorPlatform.Api

# 5. Web: http://localhost:5173
cd web && npm ci && npm run dev
```

Ghi chú:
- Windows không có `openssl`: dùng Git Bash, hoặc tự đặt chuỗi ngẫu nhiên đủ dài (khoá JWT ít nhất 32 byte; mật khẩu seed ít nhất 8 ký tự có chữ và số).
- Thiếu `Jwt:SigningKey` thì API dừng ngay khi khởi động; thiếu mật khẩu seed thì API chỉ cảnh báo và bỏ qua phần demo tương ứng.
- Kiểm tra sống: `curl http://localhost:5080/health`.
- Danh sách tài khoản demo và cách đặt lại dữ liệu: mục "Seed dữ liệu" trong [../README.md](../README.md).
- Thư mục `uploads/` (bằng cấp, tệp chat, tài liệu AI) nằm cạnh API và đã gitignore.

### Ollama

Cài trực tiếp trên máy (khuyến nghị trên Windows/macOS vì dùng GPU dễ hơn) hoặc chạy trong Docker:

```bash
docker compose -f infra/docker-compose.yml --profile ollama up -d
# có GPU NVIDIA:
docker compose -f infra/docker-compose.yml -f infra/docker-compose.gpu.yml --profile ollama up -d
```

Cả hai cách nghe ở `localhost:11434` nên backend không cần đổi cấu hình. Phần cứng và số đo thật: [adr/0014-model-va-phan-cung.md](adr/0014-model-va-phan-cung.md). Tóm tắt trung thực: `qwen2.5:7b-instruct` là model duy nhất đạt ngưỡng chất lượng, nhưng trên GPU 4 GB token đầu mất khoảng 9 giây khi có RAG; mục tiêu dưới 3 giây **chưa đạt** trên máy dev.

Chưa có Ollama hoặc muốn chạy nhanh để xem giao diện: đặt `AI__Provider=Fake` (câu trả lời giả lập, dùng cho test/E2E) trước khi chạy API.

## 3. Chạy trọn bộ trong Docker (profile `app`)

Dựng thêm API và web (nginx) trong Docker, hữu ích khi muốn thử như môi trường thật mà không cài .NET/Node:

```bash
export APP_JWT_KEY="$(openssl rand -base64 48)"
export APP_ADMIN_PASSWORD="$(openssl rand -base64 18)"
export APP_DEMO_PASSWORD="$(openssl rand -base64 18)"
docker compose -f infra/docker-compose.yml --profile app up -d --build
```

- Web: http://localhost:5173, API: http://localhost:5080 (đổi bằng `WEB_PORT`, `API_PORT`).
- API chạy ở môi trường Development trong container: tự migrate, seed demo, dùng cổng thanh toán giả lập; AI nối tới Ollama của máy qua `host.docker.internal:11434` (đổi bằng `APP_AI_ENDPOINT`, hoặc thêm `--profile ollama` và đặt `APP_AI_ENDPOINT=http://ollama:11434`).
- Thiếu một trong ba biến `APP_*` thì container `api` tự dừng với lỗi cấu hình; không ảnh hưởng `docker compose up` thường (không có profile `app`).
- Dừng: `docker compose -f infra/docker-compose.yml --profile app down` (thêm `-v` nếu muốn xoá cả dữ liệu).

## 4. Chạy offline (chứng minh AI cục bộ)

Có ba lớp bằng chứng, xem [adr/0014-model-va-phan-cung.md](adr/0014-model-va-phan-cung.md):

| Lớp | Cách | Trạng thái |
|---|---|---|
| (a) test tự động | chạy trong CI (`Category!=AI`): từ chối `AI:Endpoint` không cục bộ, chặn host lạ | có |
| (b) mạng Docker cô lập | `infra/docker-compose.offline.yml` + `ai/scripts/offline-smoke.sh` | có, log ở `docs/screenshots/phase-7/offline-smoke.txt` |
| (c) tắt Wi-Fi thật | làm tay theo các bước dưới | **chưa làm** |

Lớp (b):

```bash
export OFFLINE_DB_PASSWORD="$(openssl rand -hex 16)"
export OFFLINE_JWT_KEY="$(openssl rand -base64 48)"
export OFFLINE_ADMIN_PASSWORD="$(openssl rand -base64 18)"
export OFFLINE_DEMO_PASSWORD="$(openssl rand -base64 18)"
docker compose -f infra/docker-compose.offline.yml up -d --build
bash ai/scripts/offline-smoke.sh          # PowerShell: ai/scripts/offline-smoke.ps1
docker compose -f infra/docker-compose.offline.yml down -v
```

Mạng của compose này là `internal: true`: container không có đường ra Internet. Ollama trong container dùng model có sẵn của máy (mount chỉ đọc, mặc định `~/.ollama/models`, đổi bằng `OLLAMA_MODELS_DIR`) và chạy 3B trên CPU vì 7B không vừa RAM cùng Docker. Whisper lấy từ `ai/models/ggml-base.bin` (tải bằng `ai/scripts/pull-whisper.sh`).

Lớp (c), làm tay trước buổi bảo vệ nếu muốn có bằng chứng: bật Ollama native và chạy `dotnet run` + `npm run dev` như mục 2, **rồi** tắt Wi-Fi/rút mạng, đăng nhập, hỏi trợ giảng, tải một tài liệu, hỏi có trích dẫn, sinh quiz, ghi âm; chụp ảnh có biểu tượng mất mạng vào `docs/screenshots/phase-7/offline-*.png`. Lưu ý Google STUN (`stun.l.google.com`) và Jitsi dự phòng của phòng học cần Internet, nhưng không ảnh hưởng trợ giảng.

## 5. Chạy test

```bash
dotnet test backend/TutorPlatform.slnx --filter "Category!=AI"     # Testcontainers: cần Docker đang chạy
cd web && npm run lint && npm run test -- --run                     # unit/component
cd web && npm run e2e                                               # Playwright, xem mục E2E trong README
cd mobile && flutter analyze && flutter test
```

Bộ đánh giá AI cần Ollama thật (mất khoảng 18 phút với 7B): `backend/scripts/eval-in-docker.sh`, kết quả ghi vào `ai/eval/results/`.

## 6. Mobile (Flutter)

```bash
cd mobile
flutter pub get
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5080     # Android emulator (10.0.2.2 = máy host)
```

| Môi trường | `API_BASE_URL` |
|---|---|
| Android emulator | `http://10.0.2.2:5080` |
| Thiết bị thật cùng Wi-Fi | `http://<IP LAN máy dev>:5080` (mở cổng 5080 ở tường lửa) |
| iOS simulator | `http://localhost:5080` |

Để thiết bị ngoài máy gọi được API, chạy API nghe mọi địa chỉ: `dotnet run --project backend/src/TutorPlatform.Api --launch-profile http -- --urls http://0.0.0.0:5080`, và đặt `Payments__Simulator__BaseUrl` thành địa chỉ mà thiết bị truy cập được (emulator: `http://10.0.2.2:5080`) vì WebView thanh toán chỉ cho phép đúng host đó. Chi tiết: [../mobile/README.md](../mobile/README.md).

### APK debug (cài thử)

```bash
cd mobile
flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5080
adb install -r build/app/outputs/flutter-apk/app-debug.apk
```

Bản debug được phép dùng HTTP thường (cleartext) để gọi máy dev.

### APK release (ký bằng keystore của bạn)

Bản release bắt buộc HTTPS, ký bằng khoá riêng, thiếu khoá thì Gradle báo lỗi (không ký bằng khoá debug). Tạo keystore **ngoài repo** và giữ kín:

```bash
keytool -genkey -v -keystore ~/tutorplatform-release.jks -alias tutorplatform -keyalg RSA -keysize 2048 -validity 10000
```

Build cục bộ: tạo `mobile/android/key.properties` (đã gitignore) với `storeFile`, `storePassword`, `keyAlias`, `keyPassword`, hoặc đặt biến môi trường `TP_KEYSTORE_FILE`, `TP_KEYSTORE_PASSWORD`, `TP_KEY_ALIAS`, `TP_KEY_PASSWORD`; rồi:

```bash
flutter build apk --release --dart-define=API_BASE_URL=https://<host-api-cua-ban>
```

Phát hành tự động qua GitHub Releases khi đẩy tag `v*`: xem workflow `.github/workflows/release-apk.yml` và các secrets cần tạo ở [DEPLOY-CHECKLIST.md](DEPLOY-CHECKLIST.md) mục keystore Android. Mobile chưa có thông báo đẩy FCM; thông báo chỉ nhận realtime khi ứng dụng đang mở.

## 7. Xử lý sự cố

### Windows chặn DLL (Smart App Control / App Control for Business)

Triệu chứng: `dotnet test` lỗi `FileLoadException ... An Application Control policy has blocked this file` (hoặc mã `0x800711C7`), hoặc `flutter test` không chạy được `flutter_tester.exe`. Đây là chính sách của máy, không phải lỗi code. Lỗi có thể lúc có lúc không: thử chạy trên máy trước, bị chặn thì chạy trong Docker như CI:

```bash
backend/scripts/test-in-docker.sh                                           # mọi test trừ Category=AI
backend/scripts/test-in-docker.sh --filter "FullyQualifiedName~Migration"   # tham số truyền tiếp cho dotnet test
```

Script dùng container `mcr.microsoft.com/dotnet/sdk:10.0`, Testcontainers tạo PostgreSQL "anh em" qua `/var/run/docker.sock`, gói NuGet cache trong volume `tutorplatform-nuget`. Docker Engine trên Linux (không phải Docker Desktop) phải đặt `TESTCONTAINERS_HOST_OVERRIDE` thành IP bridge (thường `172.17.0.1`). Các lệnh khác bị chặn tương tự (`dotnet ef database update`, test Flutter) cũng chạy trong container SDK/Flutter 3.47.9. Lựa chọn khác: tắt Smart App Control hoặc đặt repo trong Dev Drive. Không cố vượt chính sách hệ thống.

### Android emulator không lên hoặc `adb` báo `offline`

Máy 16 GB RAM chạy emulator Pixel_8 (API 37) cùng Ollama và Docker thường hết bộ nhớ: emulator không boot được hoặc `adb` chuyển `offline` sau vài phút. Cách xử lý: tắt Ollama/Docker không cần, dùng emulator cấu hình nhỏ hơn, hoặc cắm điện thoại thật cùng Wi-Fi (xem bảng `API_BASE_URL`). Ảnh màn hình mobile trong `docs/screenshots/phase-7/` là ảnh golden từ widget test, không phải ảnh emulator.

### Lỗi NDK khi build APK

`android/app/build.gradle.kts` ghim `ndkVersion = "30.0.16248370"`. Cài đúng bản đó (`sdkmanager "ndk;30.0.16248370"`) hoặc sửa dòng này cho khớp máy. CI chỉ chạy analyze và test nên không cần NDK.

### Video phòng học trên emulator không nối

Trình duyệt web gửi địa chỉ ICE dạng mDNS `.local` mà emulator không phân giải được. Dùng điện thoại thật cùng Wi-Fi, hoặc tắt cờ `WebRtcHideLocalIpsWithMdns` của trình duyệt khi thử. Chỉ có STUN thì một số mạng (NAT đối xứng, mạng công ty chặn UDP) không gọi P2P được: dùng link dự phòng `fallbackMeetingUrl` (Jitsi). Video hai chiều qua WebRTC chưa kiểm được trên emulator và chưa thử với camera/mic vật lý qua NAT/TURN (ghi ở [PROGRESS.md](PROGRESS.md)).

### Cổng 11434 bận

Ollama cài trực tiếp đã chiếm cổng này; đừng bật `--profile ollama` cùng lúc.

### API không khởi động

| Thông báo/triệu chứng | Nguyên nhân thường gặp |
|---|---|
| lỗi về `Jwt:SigningKey` | chưa đặt user-secrets (mục 2, bước 3) |
| lỗi Critical về bảng chưa tồn tại | chưa migrate: chạy bằng profile `http` (có `Database__MigrateOnStartup=true`) |
| từ chối `AI:Endpoint` | địa chỉ AI không phải cục bộ; đặt `AI__AllowRemoteEndpoint=true` có chủ ý và kèm header bí mật |
| cảnh báo bỏ qua phần demo | chưa đặt `Seed:AdminPassword`/`Seed:DemoPassword` |
| VNPay thiếu `TmnCode`/`HashSecret` | `Payments:Provider=VnPay` nhưng chưa đặt khoá; dev dùng `Simulated` |

### Dữ liệu demo "cũ"

Seed dùng thời gian tương đối theo lúc chạy nên lịch sắp tới dần thành quá khứ. Chạy `infra/scripts/reset-demo.sh` (hoặc `.ps1`) vào sáng ngày bảo vệ; script hỏi xác nhận (gõ `reset`) rồi xoá CSDL dev trong container postgres và tạo lại rỗng; lần chạy API kế tiếp tự seed lại.

### Áp migration lên CSDL dev khi máy chặn DLL

Chạy `dotnet ef database update` trong container SDK, xem lệnh ở mục "Việc cần bạn xác nhận" của [DEPLOY-CHECKLIST.md](DEPLOY-CHECKLIST.md).
