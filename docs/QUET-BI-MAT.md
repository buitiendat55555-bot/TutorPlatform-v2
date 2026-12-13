# Quét bí mật toàn bộ lịch sử git (trước khi chuyển repo sang public)

- **Ngày quét:** 2026-12-13.
- **Phạm vi:** repo gốc `C:/DoAn/TutorPlatform` (chứa `.git` của mọi worktree). Gồm mọi nhánh local và remote (`--all`), 64 ref nhánh.
- **Tài liệu này không ghi giá trị nào.** Chỉ ghi loại khoá, tệp và commit.

## 1. Gitleaks

```bash
docker run --rm -v "C:/DoAn/TutorPlatform:/repo" zricethezav/gitleaks:latest \
  git /repo --log-opts="--all" --redact
```

Gitleaks quét 576 commit (khoảng 23,9 MB) và báo **10 phát hiện**, đều thuộc luật `generic-api-key`. Từng phát hiện đã được xem lại:

| # | Loại | Tệp | Commit | Đánh giá |
|---|---|---|---|---|
| 1 | Mật khẩu admin dùng trong test | `backend/tests/.../Assignments/AssignmentEndpointsTests.cs` | `abfe6863` | Giá trị giả, chỉ dùng cho integration test (Testcontainers) |
| 2 | Mật khẩu admin dùng trong test | `backend/tests/.../Gamification/GamificationTests.cs` | `921b9d43` | Như mục 1 |
| 3 | Mật khẩu admin dùng trong test | `backend/tests/.../Seeding/StartupSeedingTests.cs` | `1059eb52` | Như mục 1 |
| 4 | Mật khẩu admin dùng trong test | `backend/tests/.../Seeding/SeedingTests.cs` | `f5feacae` | Như mục 1. Có chú thích "chỉ dùng trong test" |
| 5 | Khoá ký JWT dùng trong test | `backend/tests/.../Infrastructure/ApiFactory.cs` | `a4d65bf7` | Chuỗi tự mô tả là khoá chỉ dùng cho test |
| 6 | HashSecret VNPay giả | `backend/tests/.../Infrastructure/ApiFactory.cs` | `5c6124da` | Khoá giả để test tự ký IPN; không phải khoá sandbox thật |
| 7 | Token mẫu | `backend/tests/.../Auth/PreAccountTakeoverTests.cs` | `1952539f` | Base64 của một chuỗi chữ mẫu, không phải token thật |
| 8–10 | Mật khẩu demo/admin, khoá JWT cho E2E | `web/.env.e2e.example` | `9918c869` | Giá trị mẫu kiểu "đổi mật khẩu", "thay bằng khoá ngẫu nhiên". CI tự sinh giá trị ngẫu nhiên |

## 2. Tệp nhạy cảm từng bị commit

Đã tìm mọi tệp từng được **thêm** vào bất kỳ commit nào, trên mọi nhánh, khớp các mẫu sau: `.env*`, `appsettings*.json`, `google-services.json`, `GoogleService-Info.plist`, `key.properties`, `*.jks`, `*.keystore`, `*.p12`, `*.pfx`, `*.pem`, `id_rsa`, `secrets.json`, `deploy-secrets*`, `demo-local.env`, `release-signing*`, `credentials*`.

| Tệp | Kết luận |
|---|---|
| `.env.example`, `web/.env.example`, `web/.env.production.example`, `web/.env.e2e.example`, `infra/.env.production.example`, `infra/tunnel/.env.example` | Chỉ có giá trị mẫu (`CHANGE_ME…`, `changeme`, host `ep-example…neon.tech`, `srv-xxxx`) hoặc để trống |
| `backend/src/TutorPlatform.Api/appsettings.json`, `appsettings.Production.json` | Mọi trường bí mật (`SigningKey`, `HashSecret`, `AdminPassword`, `DemoPassword`, `Password`) đều là chuỗi rỗng ở mọi phiên bản trong lịch sử |
| `.env` thật, `google-services.json`, `key.properties`, `*.jks`, `*.keystore`, `*.p12`, `*.pfx`, `*.pem` | **Chưa từng bị commit** |

## 3. Tìm thêm theo định dạng khoá của dịch vụ cloud

Đã tìm trong toàn bộ diff của lịch sử các mẫu sau:

- host Neon thật (`ep-…neon.tech`) và tiền tố mật khẩu Neon `npg_`;
- deploy hook Render có `key=`;
- khoá Google `AIza…` và OAuth client `…apps.googleusercontent.com`;
- JWT `eyJhbGciOi…`;
- `vnp_TmnCode` thật;
- khoá OpenAI `sk-…`, GitHub `ghp_…`, Brevo `xkeysib-…`;
- URL `cloudinary://`.

Kết quả chỉ ra các trường hợp vô hại:

- host `ep-example…` trong tệp mẫu;
- `srv-xxxx` trong tệp mẫu;
- `cloudinary://123…@democloud` trong unit test;
- một chuỗi `integrity` sha512 trong `package-lock.json`, khớp nhầm mẫu `AIza` khi tìm không phân biệt hoa thường.

## 4. Kết luận

**AN TOÀN ĐỂ PUBLIC.** Không có bí mật thật nào trong lịch sử git. Các phát hiện đều là giá trị giả dùng cho test hoặc giá trị mẫu.

Việc cần tự xác nhận trước khi public (không kiểm được từ repo):

- Mật khẩu admin hoặc demo đặt trên Render/Neon **khác** mật khẩu giả trong test ở mục 1. Nếu từng dùng trùng thì phải đổi trước.
- Các tệp bí mật thật nằm ngoài repo, gồm `C:\DoAn\keys\` và `C:\DoAn\deploy-secrets.txt`, và không có trong lịch sử git.
