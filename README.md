# Gia Sư Việt (TutorPlatform)

[![CI](https://github.com/buitiendat55555-bot/TutorPlatform-v2/actions/workflows/ci.yml/badge.svg)](https://github.com/buitiendat55555-bot/TutorPlatform-v2/actions/workflows/ci.yml)

Nền tảng kết nối gia sư trực tuyến, kèm ứng dụng di động và trợ giảng AI. Chạy cục bộ thì AI dùng Ollama và không gửi dữ liệu học tập ra ngoài; bản cloud dùng Gemini (dữ liệu hỏi đáp gửi tới Google). Đồ án chuyên ngành. Tên hiển thị là "Gia Sư Việt"; tên package, namespace và domain vẫn là TutorPlatform.

- Yêu cầu: [docs/YEU-CAU.md](docs/YEU-CAU.md)
- Lộ trình và trạng thái: [docs/ROADMAP.md](docs/ROADMAP.md), nhật ký số liệu thật: [docs/PROGRESS.md](docs/PROGRESS.md)
- Quyết định kiến trúc: [docs/adr/](docs/adr/)
- Hướng dẫn chạy chi tiết (dev, Docker, offline, APK, sự cố): [docs/HUONG-DAN-CHAY.md](docs/HUONG-DAN-CHAY.md)
- Việc cần tài khoản/khoá để triển khai bản demo công khai: [docs/DEPLOY-CHECKLIST.md](docs/DEPLOY-CHECKLIST.md); việc còn lại của người dùng: [docs/VIEC-CUA-TOI.md](docs/VIEC-CUA-TOI.md)

## Tính năng chính

| Nhóm | Tính năng | Web | App | Ghi chú / tài liệu |
|---|---|---|---|---|
| Tài khoản | Đăng ký, xác nhận email, đăng nhập (mật khẩu, Google), JWT + refresh token xoay vòng, 3 vai trò | ☑ | ☑ | |
| Gia sư | Hồ sơ, bằng cấp, admin duyệt, tìm kiếm/lọc, lịch rảnh | ☑ | ☑ | |
| Đặt lịch | Buổi lẻ và định kỳ, xác nhận/huỷ theo chính sách, nhắc lịch, đánh giá | ☑ | ☑ | |
| Thanh toán | VNPay sandbox, ví escrow, giải ngân, hoàn tiền, rút tiền, mã giảm giá | ☑ | ☑ (WebView) | |
| Realtime | Chat 1-1, thông báo, bảng trắng (SignalR) | ☑ | ☑ | |
| Lớp học | Phòng học video 1-1, **lớp nhóm 1 gia sư + 4 học viên** (WebRTC mesh), giải lao đồng bộ, thả cảm xúc, kiểm tra nhanh xếp hạng realtime | cơ bản | ☑ | ADR 0023 |
| Lớp học | **Nhắc treo máy**: gia sư đặt số phút, app báo khi học viên không có mặt trước camera không chạm màn hình hoặc rời khỏi app; nhận diện khuôn mặt chạy trên máy học viên, không gửi ảnh | | ☑ | [ADR 0030](docs/adr/0030-nhac-hoc-vien-treo-may.md) |
| Trợ giảng AI (Ollama, chạy trên máy) | Hỏi đáp streaming, chế độ gợi ý, RAG có trích dẫn, quiz/flashcard/tóm tắt/kế hoạch học, gợi ý gia sư bằng embedding | ☑ | ☑ | ADR 0012–0014 |
| AI + lớp học | Lời giảng chép bằng Whisper, nút "Em chưa hiểu", tóm tắt tự động sau buổi | | ☑ | ADR 0022 |
| AI + lớp học | **Tạo bài ôn từ buổi này**: 8 thẻ + 4 câu trắc nghiệm từ lời giảng và tóm tắt (Đợt 7) | | ☑ | [Báo cáo Đợt 7](docs/BAO-CAO-DOT-7.md) |
| Bài tập | Chụp/gõ đề, gợi ý từng bước; bài lời văn: model lập phương trình, **máy giải và đối chiếu lại đề** trước khi ghi "đã kiểm" | | ☑ | ADR 0024, 0025 |
| Học tập | Hỏi bằng giọng nói (đọc to), học tập trung 25 phút, thẻ ôn vuốt + Leitner, XP/huy hiệu, widget "Buổi học tới" | | ☑ | |
| Quản trị | Duyệt gia sư, người dùng, giao dịch, khiếu nại, doanh thu, tổng quan AI | ☑ | | |

Giao diện app theo nhận diện **"Vở ô li"** (Đợt 11–12, [ADR 0026](docs/adr/0026-nhan-dien-vo-o-li.md)): giấy kẻ ô + lề đỏ, lời nhắn mực tím viết tay, chế độ tối là "bảng đen", thẻ ôn lật 3D, con dấu "lời phê". Ảnh chụp trên máy ảo Android, Đợt 12 ([đủ 94 ảnh học viên + gia sư, sáng/tối](docs/screenshots/dot-12/may-ao/)):

| Trang chủ học viên | Trang chủ (tối) | Lớp học nhóm | Trợ giảng AI | Bài ôn từ buổi học | Học tập trung |
|---|---|---|---|---|---|
| <img src="docs/screenshots/dot-12/may-ao/hs-01-trang-chu-sang-sau.png" width="140"> | <img src="docs/screenshots/dot-12/may-ao/hs-01-trang-chu-toi-sau.png" width="140"> | <img src="docs/screenshots/dot-12/may-ao/gs-10-lop-nhom-trong-phong-sang-sau.png" width="140"> | <img src="docs/screenshots/dot-12/may-ao/hs-14-tro-giang-sang-sau.png" width="140"> | <img src="docs/screenshots/dot-12/may-ao/hs-07-bai-on-sang-sau.png" width="140"> | <img src="docs/screenshots/dot-12/may-ao/hs-13-tap-trung-sang-sau.png" width="140"> |

Kịch bản demo cho hội đồng: [docs/KICH-BAN-DEMO-HOI-DONG.md](docs/KICH-BAN-DEMO-HOI-DONG.md) (có kiểm thử tự động trên máy ảo, xem mục Kiểm thử). Bản nháp báo cáo đồ án và slide bảo vệ: [docs/bao-cao-do-an/](docs/bao-cao-do-an/).

## Bản demo công khai (đã triển khai, miễn phí)

| Thành phần | Địa chỉ / dịch vụ | Ghi chú |
|---|---|---|
| Web (React) | https://tutorplatform-1ex.pages.dev | Cloudflare Pages, deploy bằng upload trực tiếp (không nối Git) |
| API (.NET) | https://tutorplatform-api.onrender.com | Render Free, ngủ sau 15 phút không dùng (mở `/health` để đánh thức); health `Degraded` khi AI không sẵn sàng |
| CSDL | Neon (Postgres + pgvector) | migration áp bằng bundle, `Database__MigrateOnStartup=false` |
| Tài khoản | admin `admin@tutorplatform-demo.dev` + tài khoản demo (`Seed__Demo=true`) | mật khẩu do chủ dự án giữ, không có trong repo |
| Thanh toán | VNPay sandbox (tiền giả) | đã thanh toán thành công 1 giao dịch bằng thẻ test NCB trên cloud (return URL tự chốt đơn); chưa khai IPN URL ở trang merchant, chưa thử kịch bản huỷ/thất bại |
| Trợ giảng AI | Gemini trên cloud; Ollama khi chạy local | cloud: `AI__Provider=Gemini` (gói miễn phí, hay gặp 503/429, không có giọng nói); local: Ollama, không gửi dữ liệu ra ngoài |
| Email | Brevo SMTP (cổng 2525) | có xác nhận email; Render Free chặn cổng 25/465/587 nên dùng 2525; chưa có bằng chứng thư tới hộp thư thật |
| Tệp tải lên | Cloudinary | đã kiểm tải lên/đọc/xoá trên cloud |
| Push (FCM) | Firebase Cloud Messaging | server đã bật, app đã code; chưa thử nhận push trên máy thật |
| Gọi video (TURN) | Metered (credential tĩnh) | đã cấu hình; chưa thử relay thật trong phòng học |
| APK Android | build cục bộ `mobile/scripts/build-release-apk.sh`; bản thử LAN `mobile/scripts/build-lan-release-apk.sh <IP>` | ký bằng keystore ngoài repo. R8 + nén thư viện native cho mọi bản; bản LAN tách theo ABI: arm64-v8a 19,6 MB (trước khi giảm: release gộp 3 ABI 109,7 MB, debug 208,6 MB; số đo Đợt 13, `docs/BAO-CAO-DOT-13.md`). Chưa phát hành qua GitHub Releases |
- Sơ đồ (Mermaid): [docs/diagrams/](docs/diagrams/) gồm [use case](docs/diagrams/use-case.md), [ERD](docs/diagrams/erd.md), [kiến trúc](docs/diagrams/kien-truc.md), [triển khai](docs/diagrams/trien-khai.md), [đặt lịch](docs/diagrams/seq-dat-lich.md), [IPN thanh toán](docs/diagrams/seq-thanh-toan-ipn.md), [trợ giảng RAG](docs/diagrams/seq-tro-giang-rag.md), [chat SignalR](docs/diagrams/seq-signalr-chat.md), [trạng thái lịch đặt](docs/diagrams/state-booking.md)
- Tài liệu bảo vệ: [kịch bản demo](docs/bao-ve/kich-ban-demo.md), [câu hỏi dự kiến](docs/bao-ve/cau-hoi-du-kien.md)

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

Bước 3 cần `Jwt:SigningKey` và (để có dữ liệu demo) mật khẩu seed, xem hai mục "Bí mật của backend" và "Seed dữ liệu" bên dưới; chạy bằng `--launch-profile http` thì tự migrate và seed demo. Chạy trọn bộ trong Docker thay vì `dotnet run` và `npm run dev`: xem [docs/HUONG-DAN-CHAY.md](docs/HUONG-DAN-CHAY.md) (profile `app`).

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
| `Seed:Demo` | `false`; profile `http` trong `launchSettings.json` bật `true` | 1 admin, 3 học viên, 14 gia sư (12 đã duyệt, 2 chờ duyệt), mọi tài khoản đã xác nhận email; gia sư có môn/cấp, lịch rảnh hằng tuần (tối các ngày thường + cuối tuần), video giới thiệu; 11 lịch đặt mẫu tính tương đối theo thời điểm chạy seed (6 đã hoàn thành có đánh giá 3–5 sao và đã giải ngân, 1 định kỳ 4 tuần đã xác nhận, 1 đã xác nhận bắt đầu sau khoảng 1 giờ — bỏ qua nếu rơi sát nửa đêm, 2 chờ xác nhận, 1 buổi hôm qua đang bị khiếu nại) — mỗi cặp học viên–gia sư chỉ tạo lịch mẫu khi chưa có lịch; mỗi học viên có 2 ghi chú học tập (chờ worker embedding), 1 quiz và 1 bộ flashcard, điểm đánh giá luôn tính lại từ bảng `reviews`; mọi lịch mẫu đã trả qua cổng giả lập (payment + bút toán sổ cái), kèm 1 yêu cầu rút tiền chờ duyệt của gia sư Lan — sổ cái qua kiểm tra toàn vẹn sau seed; 2 hội thoại chat tiếng Việt (Minh Anh – thầy Phúc đã đọc hết, Khánh Linh – thầy Quân còn 1 tin chưa đọc) và thông báo mẫu đã đọc/chưa đọc dựng từ các lịch trên (hội thoại chỉ tạo khi cặp chưa có, thông báo chỉ tạo khi tài khoản demo chưa có thông báo nào) |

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
| Gia sư đã duyệt (12) | `lan.nguyen@` (Toán THPT, Hà Nội), `quan.tran@` (IELTS, online), `phuc.le@` (Lý/Hoá, TP. HCM), `ha.pham@` (Ngữ văn, Đà Nẵng), `huy.bui@` (Toán tiểu học/THCS, rảnh cả ngày), `huong.ngo@` (Hoá, Hà Nội), `khoa.do@` (Sinh, online), `duyen.phan@` (TOEIC, online), `giahuy.hoang@` (Lập trình/Tin học, online), `tram.ly@` (Tiếng Anh tiểu học/THCS, TP. HCM), `chau.trinh@` (Sử/Địa, Huế), `dang.vu@` (IELTS 8.5, online) `demo.tutorplatform.local`; học phí 160.000–500.000 đ/giờ; video giới thiệu của gia sư bổ sung để trống | mật khẩu `Seed:DemoPassword` |
| Gia sư chờ duyệt | `ducanh.vo@` (Lập trình), `mai.dang@` (Tiếng Anh tiểu học) `demo.tutorplatform.local` | mật khẩu `Seed:DemoPassword` |

Riêng stack `infra/scripts/demo-local.sh` dùng ba email ngắn cho dễ gõ: `hv@gsv.test` (thay `minhanh.nguyen@…`), `gs@gsv.test` (thay `lan.nguyen@…`), `admin@gsv.test`, chung một mật khẩu trong `C:\DoAn\keys\demo-local.env` (xem [docs/CHAY-DEMO-LOCAL.md](docs/CHAY-DEMO-LOCAL.md)). Ngoài môi trường Development, API từ chối khởi động nếu cấu hình có các tài khoản này.

**Mã giảm giá demo** (seed không cần mật khẩu, idempotent theo mã): `CHAOBAN10` giảm 10% tối đa 50.000 đ (mỗi người tối đa 3 lần), `GIAM50K` giảm cố định 50.000 đ cho đơn từ 300.000 đ (100 lượt, 1 lần/người), `HETHAN` đã hết hạn (để thử thông báo lỗi). Thử: đăng nhập học viên → `POST /api/coupons/validate` `{"code":"CHAOBAN10","amount":300000}` → `POST /api/bookings` kèm `couponCode`.

**Đặt lại dữ liệu demo:** dữ liệu mẫu dùng thời gian tương đối theo lúc seed nên sẽ "cũ" dần. Chạy `infra/scripts/reset-demo.sh` (hoặc `infra/scripts/reset-demo.ps1` trên Windows) — hỏi xác nhận, xoá CSDL dev trong container postgres rồi tạo lại rỗng; lần chạy API kế tiếp (`--launch-profile http`) tự migrate và seed lại. Thêm `--start` / `-Start` để chạy API ngay, `--yes` / `-Yes` bỏ qua câu hỏi. Mật khẩu vẫn lấy từ user-secrets, script không chứa mật khẩu.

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

#### Cấu hình xác thực (`Auth`, `Jwt`)

| Khoá | Mặc định | Ý nghĩa |
|---|---|---|
| `Jwt:RevocationCacheSeconds` | `30` (0–60) | Thời gian đệm trạng thái "security stamp + khoá" khi kiểm tra access token. Khoá tài khoản / đặt lại mật khẩu làm token cũ bị 401 ngay trên instance xử lý, instance khác chậm tối đa bằng số giây này. `0` = tra CSDL mọi request. |
| `Auth:RefreshCookie:Enabled` | `false` | Bật giao refresh token cho **web** qua cookie `HttpOnly`. Tắt: mọi client nhận refresh token trong body như cũ. |
| `Auth:RefreshCookie:Name` | `tp_rt` | Tên cookie. |
| `Auth:RefreshCookie:SameSite` | `Lax` | `Lax`, `Strict` hoặc `None` (cross-site; bắt buộc `Secure`, nếu không API không khởi động). |
| `Auth:RefreshCookie:Path` | `/api/auth` | Trình duyệt chỉ gửi cookie tới `/api/auth/*`. |
| `Auth:RefreshCookie:Domain` | (trống) | Tuỳ chọn, vd. `.example.com` khi web và API cùng site. |
| `Auth:RefreshCookie:Secure` | tự động | Trống = `Secure` ở mọi môi trường trừ Development/Testing. |

Khi bật cookie, `Cors:AllowedOrigins` phải liệt kê rõ từng origin (không `*`), CORS tự thêm `Access-Control-Allow-Credentials`. Client web phải gửi header `X-Client: web` và `credentials: "include"`; `/api/auth/refresh` và `/logout` đọc cookie khi body trống và yêu cầu `Origin` thuộc danh sách cho phép. Mobile không gửi `X-Client` nên không đổi. Đánh đổi và lý do mặc định tắt: [ADR 0017](docs/adr/0017-refresh-token-cookie.md).


Thử nhanh luồng đăng ký: gọi `register` trong Scalar → mở Mailpit (http://localhost:8025) lấy `userId` và `token` từ link → gọi `confirm-email` kèm mật khẩu → `login` → bấm *Authorize* trong Scalar, dán `accessToken` → gọi `GET /api/users/me`.

### API giai đoạn 2 — nghiệp vụ gia sư

Enum trong JSON là chuỗi (`"Online"`, `"Pending"`, `"Monday"`…); thời gian ISO 8601 UTC, lịch rảnh là giờ Việt Nam (`"18:00"`); tiền là VND.

**Danh mục & tìm kiếm (ẩn danh)** — nhóm `/api/tutors` giới hạn `RateLimiting:Public` (mặc định 120 request/phút/IP)

| Method | Route | Ghi chú |
|---|---|---|
| GET | `/api/catalog/subjects`, `/api/catalog/grade-levels` | danh mục môn học, cấp học |
| GET | `/api/tutors?subjectId=&gradeLevelId=&minRate=&maxRate=&minRating=&mode=&area=&q=&sort=&page=&pageSize=` | chỉ gia sư đã duyệt; `sort` = `rating` (mặc định), `price_asc`, `price_desc`, `experience`, `newest` |
| GET | `/api/tutors/{id}` | hồ sơ công khai: môn/cấp, lịch rảnh, video, điểm — không có bằng cấp, email |
| GET | `/api/tutors/{id}/reviews?page=&pageSize=` | đánh giá, tên học viên đã rút gọn |
| GET | `/api/tutors/{id}/busy?from=&to=` | khoảng bận (≤ 31 ngày), chỉ thời gian |

**Gia sư tự quản lý** — vai trò `Tutor`

| Method | Route | Ghi chú |
|---|---|---|
| GET/PUT | `/api/tutors/me/profile` | upsert hồ sơ (lần đầu 201 `Pending`; sửa hồ sơ `Rejected` ⇒ nộp lại `Pending`) |
| PUT | `/api/tutors/me/subjects` | thay tập `[{subjectId, gradeLevelId}]` (1–20) |
| GET/PUT | `/api/tutors/me/availability` | thay tập khung rảnh hằng tuần (bước 30 phút, ≤ 50 khung, không chồng lấn) |
| POST | `/api/tutors/me/certificates` | multipart `title` + `file`: PDF/PNG/JPEG kiểm magic bytes, ≤ 5 MB, ≤ 10 file |
| DELETE | `/api/tutors/me/certificates/{id}` | chỉ bằng của mình |
| GET | `/api/tutors/me/certificates/{id}/file` | tải file (không phục vụ tĩnh) |

**Quản trị gia sư** — vai trò `Admin`

| Method | Route | Ghi chú |
|---|---|---|
| GET | `/api/admin/tutors?status=&page=&pageSize=` | danh sách hồ sơ theo trạng thái |
| GET | `/api/admin/tutors/{id}` | chi tiết kèm bằng cấp |
| GET | `/api/admin/tutors/{id}/certificates/{certId}/file` | tải bằng cấp |
| POST | `/api/admin/tutors/{id}/approve`, `/reject` (`{reason}`) | duyệt / từ chối hồ sơ `Pending` |

**Đặt lịch & đánh giá** — đã đăng nhập; chỉ học viên/gia sư của booking (hoặc Admin khi xem) thấy được, người khác nhận 404

| Method | Route | Quyền |
|---|---|---|
| POST | `/api/bookings` | `Student` — `{tutorId, subjectId, gradeLevelId, mode, startsAt, durationMinutes, weeks?, couponCode?}`; `weeks` 1 = đơn lẻ, 2–12 = định kỳ hằng tuần; `couponCode` áp mã giảm giá (xem "Mã giảm giá" bên dưới; mã sai ⇒ 404 `coupon.not_found` / 400 `coupon.*`); trùng giờ ⇒ 409 `booking.slot_taken` ([ADR 0004](docs/adr/0004-chong-dat-trung-lich-bang-exclusion-constraint.md)) |
| GET | `/api/bookings?as=student\|tutor&status=&page=&pageSize=` | lịch của tôi |
| GET | `/api/bookings/{id}` | học viên, gia sư của booking hoặc Admin |
| POST | `/api/bookings/{id}/confirm`, `/reject` | `Tutor` chủ booking; xác nhận cần hồ sơ còn công khai (409 `booking.tutor_not_available`) và lịch chưa hết hạn chờ (409 `booking.expired`) |
| POST | `/api/bookings/{id}/cancel` (`{reason}`) | học viên (lịch đã xác nhận: chỉ khi buổi **sắp tới** gần nhất còn ≥ `Booking:FreeCancellationHours` giờ) hoặc gia sư (bắt buộc lý do). Chỉ huỷ buổi sắp tới; buổi đã qua giờ chưa chốt giữ `Scheduled` để gia sư `complete`/`no-show` (booking vẫn `Cancelled`); không còn buổi sắp tới ⇒ gia sư 409 `booking.no_upcoming_sessions` |
| POST | `/api/bookings/{id}/sessions/{sessionId}/complete`, `/no-show` | `Tutor` chủ booking, sau giờ kết thúc buổi (cả trên booking `Cancelled` cho buổi đã qua giờ trước lúc huỷ) |
| POST | `/api/bookings/{id}/review` (`{rating, comment}`) | `Student` chủ booking, khi có ≥ 1 buổi đã hoàn thành; mỗi booking một đánh giá |

**Cấu hình** (`appsettings.json`, ghi đè bằng biến môi trường dạng `Reminders__Interval`)

| Khoá | Mặc định | Ý nghĩa |
|---|---|---|
| `FileStorage:RootPath` | `uploads` | thư mục lưu bằng cấp (tương đối theo content root, ngoài wwwroot, đã gitignore) |
| `Booking:FreeCancellationHours` | `24` | học viên huỷ lịch đã xác nhận trước buổi sắp tới gần nhất ít nhất bấy nhiêu giờ |
| `Booking:PendingTtlHours` | `48` | lịch chờ hết hạn (`Expired`) nếu gia sư không phản hồi sau bấy nhiêu giờ, hoặc khi buổi đầu đã tới |
| `Booking:MaxPendingPerStudent` | `3` | số lịch chờ tối đa của một học viên |
| `Booking:MaxPendingPerTutor` | `1` | số lịch chờ tối đa của một học viên với cùng gia sư |
| `Reminders:Enabled` | `true` | bật job nền nhắc lịch + hết hạn lịch chờ ([ADR 0005](docs/adr/0005-background-job-nhac-lich.md)) |
| `Reminders:Interval` | `00:05:00` | chu kỳ chạy (10 giây – 1 giờ) |
| `Reminders:LeadTime` | `1.00:00:00` | gửi email nhắc cho buổi bắt đầu trong khoảng này (1 giờ – 7 ngày) |
| `Reminders:BatchSize` | `100` | số buổi tối đa mỗi lần chạy |
| `RateLimiting:Public:PermitLimit`, `:WindowSeconds` | `120`, `60` | giới hạn request ẩn danh cho nhóm `/api/tutors` |
| `RateLimiting:BookingCreate:PermitLimit`, `:WindowSeconds` | `10`, `60` | giới hạn `POST /api/bookings` theo người dùng (chưa xác thực: theo IP) |

Thử nhanh với dữ liệu demo: đăng nhập `minhanh.nguyen@demo.tutorplatform.local` → `GET /api/tutors?sort=rating` → `GET /api/tutors/{id}/busy` → `POST /api/bookings` → đăng nhập gia sư tương ứng → `POST /api/bookings/{id}/confirm`.

### Thanh toán — giai đoạn 3

Lịch đặt mới ở `AwaitingPayment`, giữ chỗ 15 phút; học viên trả trước (qua cổng hoặc bằng số dư ví) ⇒ `Pending`, tiền nằm trong **escrow** cho tới khi gia sư xác nhận và buổi học hoàn thành. Hết cửa sổ khiếu nại 24 giờ, job nền giải ngân cho gia sư (trừ phí nền tảng, % chốt lúc học viên trả tiền). Gia sư không chốt buổi đã qua thì 48 giờ sau giờ kết thúc hệ thống tự đánh dấu hoàn thành (`completedAutomatically`), cửa sổ khiếu nại vẫn áp dụng — tiền escrow không kẹt. Huỷ hợp lệ, gia sư từ chối, lịch hết hạn ⇒ hoàn 100% vào ví nội bộ; người dùng rút về ngân hàng, admin duyệt và chuyển khoản thủ công. Mọi biến động tiền là bút toán ghi sổ kép ([ADR 0006](docs/adr/0006-vi-escrow-so-cai-ghi-so-kep.md)); quyết định trả trước và cổng giả lập: [ADR 0007](docs/adr/0007-thanh-toan-truoc-va-cong-gia-lap.md).

**Chọn cổng** (`Payments:Provider`)

| Giá trị | Khi nào | Hành vi |
|---|---|---|
| bỏ trống | mặc định | `Simulated` ở Development/Testing, `VnPay` ở môi trường khác |
| `Simulated` | dev/demo không cần tài khoản VNPay | URL thanh toán trỏ tới trang giả lập của chính API (`/api/payments/simulator`, có nút "thành công"/"thất bại"); trang tự ký tham số rồi gọi **cùng handler IPN** như VNPay thật và chuyển về `App:WebBaseUrl/payments/result`. Chỉ chạy ở Development/Testing; môi trường khác phải bật rõ `Payments:Simulator:AllowInNonDevelopment=true` (demo công khai: log cảnh báo lúc khởi động và admin không duyệt được rút tiền — 409 `withdrawal.simulated_funds`) |
| `VnPay` | sandbox VNPay thật | cần `VnPay:TmnCode`, `VnPay:HashSecret`, `VnPay:ReturnUrl` (API không khởi động nếu thiếu) |

Dùng trang giả lập: chạy API như bình thường (profile `http`) → đăng nhập học viên → `POST /api/bookings` → `POST /api/bookings/{id}/payments` → mở `paymentUrl` trong trình duyệt → bấm *Thanh toán thành công* → `GET /api/payments/{txnRef}` trả `Succeeded`, lịch chuyển `Pending`.

**Thử sandbox VNPay thật**: đăng ký merchant sandbox tại https://sandbox.vnpayment.vn/devreg/ để nhận mã website và khoá ký, rồi đặt bằng user-secrets (giá trị dưới đây là giả — **không commit khoá thật**):

```bash
dotnet user-secrets set "Payments:Provider" "VnPay" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "VnPay:TmnCode" "ABCD1234" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "VnPay:HashSecret" "KHOA-GIA-THAY-BANG-KHOA-SANDBOX" --project backend/src/TutorPlatform.Api
dotnet user-secrets set "VnPay:ReturnUrl" "http://localhost:5080/api/payments/vnpay/return" --project backend/src/TutorPlatform.Api
```

VNPay gọi IPN từ Internet nên máy dev cần URL công khai: chạy `cloudflared tunnel --url http://localhost:5080` (hoặc `ngrok http 5080`), rồi khai báo `https://<ten-mien-tam>/api/payments/vnpay/ipn` làm IPN URL trong trang quản trị merchant sandbox. Không có URL công khai thì thanh toán vẫn hiện thành công trên trang VNPay nhưng lịch không đổi trạng thái (return URL chỉ để hiển thị, không ghi DB). Môi trường Render/Docker đặt bằng biến môi trường `Payments__Provider`, `VnPay__TmnCode`, `VnPay__HashSecret`, `VnPay__ReturnUrl`.

**Endpoint** — ví và rút tiền dành cho `Student`/`Tutor` (chỉ dữ liệu của chính mình; của người khác ⇒ 404)

| Method | Route | Quyền / ghi chú |
|---|---|---|
| POST | `/api/bookings/{id}/payments` | `Student` chủ lịch `AwaitingPayment` → `{paymentUrl, txnRef, expiresAt}`; giới hạn `RateLimiting:PaymentCreate` |
| POST | `/api/bookings/{id}/pay-with-wallet` | `Student` chủ lịch — trả bằng số dư Available (thiếu ⇒ 400 `wallet.insufficient_funds`) |
| GET | `/api/payments/{txnRef}` | chủ giao dịch — trạng thái thật của thanh toán |
| GET | `/api/payments/vnpay/ipn` | ẩn danh (VNPay gọi) — kiểm chữ ký HMAC-SHA512, đúng `vnp_TmnCode`, đủ tham số kết quả (thiếu/có tham số của request ⇒ `97`), trả `{RspCode, Message}`; giới hạn `RateLimiting:PaymentCallback` theo IP |
| GET | `/api/payments/vnpay/return` | ẩn danh — kiểm chữ ký rồi chuyển về trang kết quả web; giới hạn `RateLimiting:PaymentCallback` |
| GET, POST | `/api/payments/simulator` | ẩn danh, chỉ khi `Provider=Simulated` và môi trường Development/Testing (hoặc `Payments:Simulator:AllowInNonDevelopment=true`); giới hạn `RateLimiting:PaymentCallback` |
| POST | `/api/bookings/{id}/sessions/{sessionId}/dispute` (`{reason}`) | `Student` chủ lịch, trong 24 giờ sau khi buổi hoàn thành ⇒ dừng giải ngân; giới hạn `RateLimiting:DisputeCreate` |
| GET | `/api/wallet` | số dư `available`, `escrow`, `withdrawalHold` |
| GET | `/api/wallet/transactions?page=&pageSize=` | lịch sử bút toán của mình |
| POST | `/api/withdrawals` (`{amount, bankName, bankAccount, accountHolder}`) | ≥ `Payments:MinWithdrawal`, ≤ Available, tối đa 1 yêu cầu chờ duyệt; giới hạn `RateLimiting:WithdrawalCreate` |
| GET | `/api/withdrawals?page=&pageSize=` | yêu cầu rút của mình (số tài khoản đã che) |
| POST | `/api/withdrawals/{id}/cancel` | chủ yêu cầu, khi còn `Requested` |
| GET | `/api/admin/withdrawals?status=&page=&pageSize=`, `/api/admin/withdrawals/{id}` | `Admin` (chi tiết có số tài khoản đầy đủ) |
| POST | `/api/admin/withdrawals/{id}/approve` (`{reference?}`), `/reject` (`{reason}`) | `Admin` — xác nhận đã chuyển khoản / trả lại số dư |
| GET | `/api/admin/disputes?status=&page=&pageSize=` | `Admin` |
| POST | `/api/admin/disputes/{id}/resolve` (`{action: release\|refund, note}`) | `Admin` — trả gia sư hoặc hoàn học viên |
| GET | `/api/admin/payments?status=&from=&to=&page=&pageSize=` | `Admin` — giao dịch cổng |
| GET | `/api/admin/finance/summary?from=&to=` | `Admin` — tiền vào, trả bằng ví, đang giữ, giải ngân, phí, hoàn, rút |
| GET | `/api/admin/finance/integrity` | `Admin` — kiểm bất biến sổ cái (tổng số dư = 0, số dư = tổng bút toán, journal cân bằng, payment thành công có journal nạp, không tài khoản người dùng âm, escrow = tiền các buổi đang giữ) |

**Cấu hình** (mục `Payments`, khoá VNPay chỉ qua user-secrets/biến môi trường; `appsettings.json` để trống)

| Khoá | Mặc định | Ý nghĩa |
|---|---|---|
| `Payments:Provider` | trống | `Simulated` hoặc `VnPay` (xem trên) |
| `Payments:PaymentTimeoutMinutes` | `15` | thời gian giữ chỗ lịch chờ thanh toán |
| `Payments:DisputeWindowHours` | `24` | cửa sổ khiếu nại sau khi buổi hoàn thành/vắng mặt |
| `Payments:AutoCompleteAfterHours` | `48` | gia sư không chốt buổi đã trả tiền sau ngần này giờ kể từ giờ kết thúc ⇒ hệ thống tự hoàn thành (lịch đã xác nhận hoặc đã huỷ còn buổi quá giờ) |
| `Payments:PlatformFeePercent` | `10` | phí nền tảng mỗi buổi giải ngân (làm tròn VND, AwayFromZero); % được chốt vào lịch lúc thanh toán (`bookings.platform_fee_percent`), đổi cấu hình không ảnh hưởng lịch đã trả |
| `Payments:ReleaseBatchSize` | `100` | số buổi tối đa mỗi lần chạy job giải ngân |
| `Payments:MinWithdrawal` | `50000` | số tiền rút tối thiểu (VND) |
| `Payments:Simulator:HashSecret`, `:BaseUrl` | trống (sinh ngẫu nhiên mỗi lần chạy), `http://localhost:5080` | khoá ký và gốc URL của cổng giả lập (khoá giả lập không phải bí mật thật) |
| `Payments:Simulator:AllowInNonDevelopment` | `false` | cho phép cổng giả lập ngoài Development/Testing (demo công khai); bật thì chặn duyệt rút tiền |
| `RateLimiting:PaymentCallback:PermitLimit`, `:WindowSeconds` | `300`, `60` | giới hạn theo IP cho IPN, return URL, trang giả lập |
| `RateLimiting:DisputeCreate:PermitLimit`, `:WindowSeconds` | `10`, `60` | giới hạn mở khiếu nại theo người dùng |
| `VnPay:TmnCode`, `VnPay:HashSecret`, `VnPay:ReturnUrl` | trống | user-secrets / biến môi trường |
| `VnPay:BaseUrl` | `https://sandbox.vnpayment.vn/paymentv2/vpcpay.html` | trang thanh toán VNPay |
| `App:WebBaseUrl` | `http://localhost:5173` | trang kết quả thanh toán của web |

Dữ liệu demo đã có sẵn tiền: đăng nhập admin → `GET /api/admin/finance/integrity` (đạt), `GET /api/admin/disputes?status=Open` (1 khiếu nại), `GET /api/admin/withdrawals?status=Requested` (yêu cầu rút của gia sư Lan).

### Mã giảm giá (coupon)

Học viên nhập mã khi đặt lịch; trả `gross − giảm`, gia sư vẫn nhận đủ, nền tảng chịu phần giảm (sổ cái ghi vào tài khoản hệ thống `PromotionExpense`, mức giảm luôn để lại tối thiểu 10.000 đ phải trả): xem [ADR 0016](docs/adr/0016-ngu-nghia-tien-cua-coupon.md). Hoàn tiền khi huỷ trả đúng số đã trả; lịch chưa thanh toán bị huỷ/hết hạn trả lại lượt dùng.

| Method | Route | Quyền / ghi chú |
|---|---|---|
| POST | `/api/coupons/validate` (`{code, amount?}`) | `Student` — `200 {valid, code, kind, value, discountAmount, finalAmount, reason, message}`; mã không dùng được vẫn 200 `valid=false` kèm `reason` `coupon.*`; không lộ giới hạn nội bộ; giới hạn `RateLimiting:CouponValidate` theo người dùng (429) |
| GET | `/api/admin/coupons?search=&isActive=&page=&pageSize=` | `Admin` |
| POST | `/api/admin/coupons` | `Admin` — `201 CouponDto`; trùng mã ⇒ 409 `coupon.code_taken`, dữ liệu sai ⇒ 400 `coupon.invalid_*` |
| PUT | `/api/admin/coupons/{id}` | `Admin` — thay toàn bộ trường; mã đã có lượt dùng không đổi code/kind/value/maxDiscount ⇒ 409 `coupon.immutable_after_use` |
| GET | `/api/admin/coupons/{id}/redemptions?page=&pageSize=` | `Admin` — lượt dùng (kèm lượt đã trả lại `releasedAt`) |

Mã lỗi: `coupon.not_found` (không có/đã tắt/chưa tới hạn), `coupon.expired`, `coupon.min_order_not_met`, `coupon.exhausted`, `coupon.user_limit_reached`, `coupon.no_discount`, `coupon.code_taken`, `coupon.immutable_after_use`, `coupon.invalid_code|value|max_discount|period|limits|max_redemptions`. Trường mới: `BookingDto`/`BookingSummaryDto` có `discountAmount`, `couponCode`, `payableAmount`; `PaymentDto` có `discountAmount`, `couponCode`; `finance/summary` có `promotionsFunded`. Cấu hình: `RateLimiting:CouponValidate:PermitLimit`, `:WindowSeconds` (`10`, `60`).

### Blog công khai

Bài viết do admin soạn; nội dung là **Markdown thuần**, server lưu nguyên văn và **không render/lọc HTML** — client phải render Markdown ở chế độ an toàn (tắt HTML thô, không dùng `innerHTML`). Ảnh bìa chỉ nhận `https`. Tối đa 5 nhãn (≤ 30 ký tự, chuẩn hoá chữ thường). Demo seed 3 bài (2 đã xuất bản, 1 nháp).

| Method | Route | Quyền / ghi chú |
|---|---|---|
| GET | `/api/blog?tag=&q=&page=&pageSize=` | Công khai (rate limit `RateLimiting:Public`) — `PagedResult` bài đã xuất bản, mới nhất trước; item `{slug, title, summary, coverImageUrl, tags, publishedAt, authorName}`; `q` khớp tiêu đề/tóm tắt |
| GET | `/api/blog/{slug}` | Công khai — thêm `bodyMarkdown`; nháp/không có ⇒ 404 `blog.not_found` |
| GET | `/api/admin/blog?status=&page=&pageSize=` | `Admin` — cả nháp; `status` = `Draft` \| `Published` |
| GET | `/api/admin/blog/{id}` | `Admin` — `AdminBlogPostDto` (có `id`, `authorId`, `status`) |
| POST | `/api/admin/blog` | `Admin` — `{slug?, title, summary, bodyMarkdown, coverImageUrl?, tags?, publish?}` ⇒ `201`; slug bỏ trống thì sinh từ tiêu đề (trùng thì thêm `-2`, `-3`) |
| PUT | `/api/admin/blog/{id}` | `Admin` — thay nội dung, giữ trạng thái; `slug` bỏ trống thì giữ slug cũ |
| POST | `/api/admin/blog/{id}/publish` · `/unpublish` | `Admin` — xuất bản (đặt `publishedAt`) / gỡ về nháp |
| DELETE | `/api/admin/blog/{id}` | `Admin` — `204` |

Mã lỗi: `blog.not_found` (404), `blog.slug_taken` (409, chỉ khi nhập slug tay hoặc đổi slug), `blog.invalid_slug|title|summary|body|cover_image|tags` (400). Các endpoint ghi của admin dùng rate limit `write`.

### Realtime — giai đoạn 4

Chat 1-1, thông báo và phòng học (bảng trắng + video WebRTC P2P) qua SignalR. Tên phương thức, sự kiện, payload và mã lỗi của hub nằm trong **[docs/realtime-contract.md](docs/realtime-contract.md)** (OpenAPI không mô tả hub). Quyết định thiết kế: [ADR 0008](docs/adr/0008-realtime-signalr-va-phat-sau-commit.md) (lưu trước – phát sau commit, hub gọi chung Command với REST, presence trong bộ nhớ, phân trang con trỏ cho tin nhắn) và [ADR 0009](docs/adr/0009-phong-hoc-webrtc-p2p.md) (WebRTC P2P, STUN/TURN, link Jitsi dự phòng, bảng trắng).

**Hub** (đều yêu cầu đăng nhập)

| URL | Dùng cho |
|---|---|
| `ws://localhost:5080/hubs/chat` | gửi tin, đang gõ, đã đọc; nhận `MessageReceived`, `TypingChanged`, `ConversationRead` |
| `ws://localhost:5080/hubs/notifications` | nhận `NotificationReceived`, `UnreadCountChanged` |
| `ws://localhost:5080/hubs/classroom` | `JoinSession`, vẽ/undo/xoá/lưu bảng trắng, `SendSignal` (offer/answer/ice/hangup) |
| `ws://localhost:5080/hubs/quiz-battle` | **Quiz Battle** (chỉ `Student`): `JoinMatch`, `Ready`, `SubmitAnswer`, `LeaveMatch`; nhận `OpponentJoined`, `PlayerPresenceChanged`, `PlayerReady`, `MatchStarted`, `QuestionStarted`, `OpponentAnswered`, `QuestionResult`, `MatchFinished` |

**Xác thực**: access token JWT gửi qua header `Authorization: Bearer` (client .NET/Dart hỗ trợ header) hoặc query `?access_token=<token>` — trình duyệt không đặt được header cho WebSocket/SSE, nên `@microsoft/signalr` dùng `accessTokenFactory` (tự gắn query). Query `access_token` chỉ được đọc ở đường dẫn `/hubs/*`. Token hết hạn (15 phút) ⇒ server đóng kết nối; client làm mới token rồi nối lại. Mỗi message ≤ 64 KB.

**Endpoint REST** (`Student`/`Tutor` cho chat; mọi người dùng đăng nhập cho thông báo và phòng học — chỉ dữ liệu của mình, của người khác ⇒ 404)

| Method | Route | Ghi chú |
|---|---|---|
| GET | `/api/conversations?page=&pageSize=` | hội thoại của mình, kèm tin cuối và `unreadCount` |
| POST | `/api/conversations` (`{tutorId}` = id hồ sơ gia sư, hoặc `{studentId}`) | học viên mở với gia sư đã duyệt; gia sư chỉ mở với học viên đã có lịch đã thanh toán với mình; đã có ⇒ 200 trả hội thoại cũ; giới hạn `RateLimiting:ChatConversationCreate` |
| GET | `/api/conversations/{id}/messages?before=&limit=` | lịch sử phân trang **con trỏ** (`nextBefore`) — ngoại lệ có chủ đích của quy tắc `?page=` (ADR 0008) |
| POST | `/api/conversations/{id}/messages` (`{type, content?, attachmentId?, clientMessageId?}`) | cùng Command với hub `SendMessage`; giới hạn `Chat:MessagePermitLimit` |
| POST | `/api/conversations/{id}/read` | đánh dấu đã đọc ⇒ sự kiện `ConversationRead` |
| POST | `/api/conversations/{id}/attachments` (multipart `file`) | ảnh/tệp ≤ 10 MB (JPEG/PNG/WebP/GIF/PDF/DOCX/XLSX/PPTX/TXT, kiểm magic bytes); giới hạn `RateLimiting:ChatAttachmentUpload` |
| GET | `/api/conversations/{id}/attachments/{attachmentId}` | tải tệp (chỉ thành viên hội thoại; `nosniff`, ảnh `inline` + CSP sandbox) |
| GET | `/api/notifications?page=&pageSize=`, `/api/notifications/unread-count` | thông báo của mình |
| POST | `/api/notifications/{id}/read`, `/api/notifications/read-all` | đánh dấu đã đọc ⇒ `UnreadCountChanged` |
| GET | `/api/quiz-battle/subjects` | **Quiz Battle** (`Student`): môn đủ câu hỏi để chơi + số câu |
| POST | `/api/quiz-battle/matches` (`{subjectKey?}`) | `Student` tạo phòng riêng ⇒ `{matchId, code, ...}` (mã 6 ký tự); tối đa 3 trận đang mở (429 `quiz_battle.too_many_open_matches`); thiếu câu hỏi 409 `quiz_battle.not_enough_questions` |
| POST | `/api/quiz-battle/matches/join` (`{code}`) | vào phòng bằng mã; 404 `quiz_battle.match_not_found`, 400 `quiz_battle.cannot_join_own`, 409 `quiz_battle.match_full`/`match_unavailable`; chủ phòng nhận `OpponentJoined` qua hub |
| POST | `/api/quiz-battle/matches/quick` (`{subjectKey?}`) | ghép nhanh: vào phòng chờ công khai cùng môn hoặc tạo phòng và chờ |
| GET | `/api/quiz-battle/matches/mine?page=&pageSize=` | lịch sử trận của tôi (đối thủ, điểm hai bên, `Win`/`Loss`/`Draw`) |
| GET | `/api/quiz-battle/leaderboard?period=week\|all&page=&pageSize=` | bảng xếp hạng (tên hiển thị, số thắng, tổng điểm; không lộ email); chỉ tính trận chơi hết |
| GET/POST/PUT | `/api/admin/quiz-battle/questions[/{id}]`, `POST .../{id}/deactivate` | `Admin` quản lý ngân hàng câu hỏi (seed sẵn ≥ 40 câu tiếng Việt) |
| GET | `/api/gamification/me` | XP, cấp độ, huy hiệu (cả chưa đạt) và 10 lần cộng điểm gần nhất của chính mình; XP cộng khi buổi học hoàn thành (+50 học viên và gia sư), khi đánh giá (+10) và khi chơi hết một trận Quiz Battle (+10, thắng thêm +25; huy hiệu `first_battle_win`), thông báo `BadgeEarned` khi nhận huy hiệu |
| POST | `/api/bookings/{bookingId}/assignments` (`{title, instructions, dueAt}`) | **Gia sư** của lịch giao bài (lịch đã trả/xác nhận/hoàn thành; tối đa 20 bài chưa chấm xong/lịch) → 201 `AssignmentDto`; thông báo `AssignmentAssigned` cho học viên |
| GET | `/api/assignments?status=&page=&pageSize=` | bài tập của tôi (học viên: của mình; gia sư: bài mình giao), mới nhất trước, `status` = `Open`/`Submitted`/`Graded` → `PagedResult<AssignmentSummaryDto>` |
| GET | `/api/assignments/{id}` | chi tiết bài (đề, bài nộp, điểm AI, điểm cuối, tên hai bên, môn); chỉ hai bên của bài, người khác 404 |
| PUT | `/api/assignments/{id}/submission` (`{text}`) | **Học viên** nộp/nộp lại trước hạn (sau hạn 409 `assignment.past_due`); +20 XP lần đầu, thông báo `AssignmentSubmitted` cho gia sư |
| POST | `/api/assignments/{id}/ai-grade` | AI chấm **sơ bộ** bài đã nộp (gia sư của bài hoặc học viên chủ bài): `aiScore` 0–10 + `aiFeedback` chỉ để tham khảo, không đổi trạng thái; AI tắt/ngoại tuyến 503 `ai.disabled`/`ai.unavailable` (không lưu gì); dùng hạn mức sinh nội dung của AI |
| POST | `/api/assignments/{id}/grade` (`{score, feedback?}`) | **Gia sư** chốt điểm cuối 0–10 bước 0,5 → `Graded`; XP cho học viên (15, hoặc 30 khi ≥ 8 điểm) và gia sư (10), thông báo `AssignmentGraded` cho học viên |
| GET | `/api/classroom/sessions/{sessionId}` | học viên/gia sư của buổi đã xác nhận: đối phương, `iceServers`, `fallbackMeetingUrl`, `canJoinFrom/canJoinUntil/canJoinNow` |

**Cấu hình**

| Khoá | Mặc định | Ý nghĩa |
|---|---|---|
| `Chat:MessagePermitLimit`, `Chat:MessageWindowSeconds` | `30`, `10` | số tin mỗi người dùng được gửi trong cửa sổ (REST và hub dùng chung) |
| `Chat:OrphanAttachmentHours` | `24` | job nền dọn tệp đính kèm tải lên mà không gắn vào tin |
| `RateLimiting:ChatConversationCreate:PermitLimit`, `:WindowSeconds` | `20`, `60` | mở hội thoại theo người dùng |
| `RateLimiting:ChatAttachmentUpload:PermitLimit`, `:WindowSeconds` | `20`, `60` | tải đính kèm theo người dùng |
| `Classroom:JoinBeforeMinutes`, `Classroom:JoinAfterMinutes` | `15`, `30` | cửa sổ vào phòng `[giờ bắt đầu − 15′, giờ kết thúc + 30′]` |
| `Classroom:DrawEventsPerSecond`, `Classroom:SignalEventsPerSecond` | `60`, `50` | giới hạn sự kiện bảng trắng / signaling mỗi kết nối |
| `Classroom:IceServers` | STUN `stun:stun.l.google.com:19302` | danh sách `{Urls[], Username?, Credential?}`; TURN thêm qua user-secrets/biến môi trường, vd. `Classroom__IceServers__1__Urls__0`, `Classroom__IceServers__1__Username`, `Classroom__IceServers__1__Credential` — **không commit credential** |
| `QuizBattle:QuestionSeconds`, `QuizBattle:ResultPauseSeconds`, `QuizBattle:CountdownSeconds` | `20`, `4`, `3` | thời gian trả lời mỗi câu / nghỉ giữa câu / đếm ngược trước câu đầu (giây) |
| `QuizBattle:DisconnectGraceSeconds`, `QuizBattle:QuestionCount` | `30`, `5` | chờ nối lại khi mất kết nối giữa trận (quá hạn ⇒ xử thua, không XP) / số câu mỗi trận |
| `QuizBattle:MaxOpenMatchesPerUser`, `QuizBattle:StaleMinutes` | `3`, `15` | số trận đang mở tối đa mỗi người / phòng chờ-trận quá hạn thì tự hết hạn |
| `QuizBattle:ActionsPerWindow`, `QuizBattle:ActionWindowSeconds` | `20`, `10` | giới hạn thao tác hub (`JoinMatch`/`Ready`/`SubmitAnswer`) mỗi người |
| `Classroom:FallbackMeetingBaseUrl` | `https://meet.jit.si/` | gốc link phòng dự phòng khi P2P không nối được; bỏ trống ⇒ không có link |

Thử nhanh với dữ liệu demo: đăng nhập `khanhlinh.le@demo.tutorplatform.local` và `quan.tran@demo.tutorplatform.local` ở hai trình duyệt → `GET /api/conversations` (đã có hội thoại mẫu) → gửi tin qua hub hoặc REST, bên kia nhận `MessageReceived`. Chỉ có STUN thì một số mạng (NAT đối xứng, mạng công ty chặn UDP) không gọi video P2P được — dùng `fallbackMeetingUrl`. Trạng thái realtime (presence, bảng trắng) nằm trong bộ nhớ một instance; chạy nhiều instance cần Redis backplane (Backlog).

### Dịch vụ ngoài (tuỳ chọn, mặc định TẮT)

Chạy cục bộ không cần biến nào dưới đây. Bật dịch vụ nào thì đặt biến của nó; cấu hình sai khi đã bật ⇒ API không khởi động (ADR 0019). Chi tiết cách lấy khoá và tự kiểm: `docs/VIEC-CUA-TOI.md` mục 6.

| Dịch vụ | Biến môi trường | Mặc định khi không đặt |
|---|---|---|
| Email Brevo | `Smtp__Host=smtp-relay.brevo.com`, `Smtp__Port=2525` (Render Free chặn 587), `Smtp__User`, `Smtp__Password`, `Smtp__From` (đã xác minh) | Mailpit `localhost:1025` |
| Cloudinary | `Storage__Provider=Cloudinary`, `CLOUDINARY_URL=cloudinary://key:secret@cloud` (`Storage__Cloudinary__Folder` tuỳ chọn) | thư mục `uploads/` |
| Push FCM | `Push__Provider=Fcm`, `Fcm__ServiceAccountJson` hoặc `Fcm__ServiceAccountPath`, `Fcm__ProjectId` (tuỳ chọn) | không gửi push |
| TURN | `Classroom__Turn__Urls__0`..., `Classroom__Turn__SharedSecret`, `Classroom__Turn__TtlSeconds` | chỉ STUN |

Endpoint liên quan: `PUT|DELETE /api/devices/push-token` (đăng nhập; body `{ "token", "platform": "android|ios" }`), `POST /api/admin/email/test` (Admin; gửi mail thử tới chính mình), `GET /api/classroom/sessions/{id}` (thêm một `iceServers` TURN có `username`/`credential` ngắn hạn khi bật TURN).

### Trợ giảng AI cục bộ — giai đoạn 7

Chạy hoàn toàn trên máy qua Ollama (`qwen2.5:7b-instruct` chat, `nomic-embed-text` embedding), không gửi dữ liệu học tập ra Internet. Kiến trúc và quyết định: [ADR 0012](docs/adr/0012-tro-giang-ai-cuc-bo.md) (cờ `AI:Provider`, SSE), [ADR 0013](docs/adr/0013-rag-pgvector.md) (RAG pgvector, trích dẫn), [ADR 0014](docs/adr/0014-model-va-phan-cung.md) (model, phần cứng, số đo, bằng chứng offline). Hợp đồng API: [docs/ai-contract.md](docs/ai-contract.md). Nhóm `/api/ai` (đăng nhập): `status`, `conversations` (+ `/{id}/messages` trả luồng SSE), `transcriptions` (Whisper), `documents` (+ `/notes`, `/{id}/chunks/{chunkId}`), sinh `quizzes`/`flashcards`/`summaries`/`study-plans`, `tutor-recommendations`, `study-items`; admin: `GET /api/admin/ai/overview` (không trả nội dung hội thoại).

| Khoá cấu hình | Mặc định | Ý nghĩa |
|---|---|---|
| `AI:Provider` | `Ollama` | `Ollama`, `Fake` (test/CI/E2E, không cần Ollama), `Disabled` (endpoint AI trả 503 `ai.disabled`) |
| `AI:Endpoint` | `http://localhost:11434` | chỉ nhận địa chỉ cục bộ, trừ khi `AI:AllowRemoteEndpoint=true` (bản demo công khai qua Cloudflare Tunnel) |
| `AI:ChatModel`, `AI:EmbeddingModel` | `qwen2.5:7b-instruct`, `nomic-embed-text` | đổi model thì chạy lại `backend/scripts/eval-in-docker.sh` |
| `AI:Quota:ChatPerDay` ... | `80`, `20` (sinh), `40` (STT) | hạn mức theo người dùng mỗi ngày |

Số đo thật (máy dev RTX 3050 4 GB, 16 GB RAM): bộ đánh giá RAG với 7B đạt mọi ngưỡng (Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00). **Thời gian tới token đầu (TTFT) chưa đạt mục tiêu dưới 3 s**: 7B nóng p50 9,25 s, 3B nóng p50 3,55 s với 5 đoạn RAG. Chạy khi ngắt Internet đã kiểm bằng test CI và mạng Docker cô lập; **chưa thử tắt Wi-Fi thật**. Chi tiết và cách khắc phục: ADR 0014.

### Bảng lệnh thường dùng

| Việc | Lệnh (từ gốc repo) |
|---|---|
| Dựng hạ tầng dev | `docker compose -f infra/docker-compose.yml up -d --wait` |
| Chạy trọn bộ trong Docker (api + web) | `docker compose -f infra/docker-compose.yml --profile app up -d --build` (cần `APP_JWT_KEY`, `APP_ADMIN_PASSWORD`, `APP_DEMO_PASSWORD` trong shell) |
| Tải model AI | `./ai/scripts/pull-models.sh` (`.\ai\scripts\pull-models.ps1`), thêm `--small` cho 3B |
| Backend | `dotnet run --project backend/src/TutorPlatform.Api` (cổng 5080, tài liệu API `/scalar`) |
| Test backend (CI) | `dotnet test backend/TutorPlatform.slnx --filter "Category!=AI"` |
| Test backend khi Windows chặn DLL | `backend/scripts/test-in-docker.sh` |
| Đánh giá AI với Ollama thật | `backend/scripts/eval-in-docker.sh` |
| Migration mới | `dotnet ef migrations add <Ten> -p backend/src/TutorPlatform.Infrastructure -s backend/src/TutorPlatform.Api` |
| Web | `cd web && npm ci && npm run dev` / `npm run lint` / `npm run test -- --run` / `npm run e2e` / `npm run gen:api` |
| Mobile | `cd mobile && flutter pub get && flutter analyze && flutter test` |
| Đặt lại dữ liệu demo | `infra/scripts/reset-demo.sh` (`infra/scripts/reset-demo.ps1`) |
| Kiểm chứng offline (mạng Docker cô lập) | `docker compose -f infra/docker-compose.offline.yml up -d --build` rồi `bash ai/scripts/offline-smoke.sh` |

## Kiểm thử

```bash
dotnet test backend/TutorPlatform.slnx --filter "Category!=AI"
cd web && npm run lint && npm run test -- --run
cd mobile && flutter analyze && scripts/test.sh            # flutter test có timeout chống treo
cd mobile && flutter test --run-skipped --tags screenshots test/screenshots   # ảnh golden 360dp sáng/tối
```

Test tích hợp backend dùng Testcontainers (PostgreSQL + pgvector) nên cần Docker đang chạy.

CI (GitHub Actions, `.github/workflows/ci.yml`) chạy các bước trên cho cả ba phần, kèm kiểm tra định dạng (CSharpier, Prettier, `dart format`) và cú pháp Docker Compose.

### Kịch bản demo trên máy ảo Android (integration_test, Đợt 13)

`mobile/integration_test/demo_flow_test.dart` chạy app thật trên máy ảo theo [kịch bản demo hội đồng](docs/KICH-BAN-DEMO-HOI-DONG.md): đăng nhập học viên → gợi ý gia sư → đặt lịch + thanh toán → phòng học → trợ giảng → chụp bài → bài ôn → học tập trung → đăng nhập gia sư → lớp nhóm → giải lao → kiểm tra nhanh.

```bash
infra/scripts/demo-local.sh --reset --start-in 16 --fast   # stack demo, phòng học mở sau ~1–15 phút
mobile/scripts/demo-e2e.sh                                # một lệnh; mật khẩu demo đọc từ tệp env cục bộ, không in/ghi log
```

Chi tiết, tham số và các lỗi kịch bản đã tìm ra: [docs/KIEM-THU-DEMO-E2E.md](docs/KIEM-THU-DEMO-E2E.md).

### Chạy E2E (Playwright)

E2E chạy trên backend thật (cổng thanh toán giả lập, không cần Ollama) và Vite dev server, ở **cổng riêng** `5180`/`5174` và **CSDL riêng** `tutorplatform_e2e` (tự migrate + seed demo) để không đụng dev server và dữ liệu đang dùng.

```bash
docker compose -f infra/docker-compose.yml up -d --wait   # cần PostgreSQL
cd web
cp .env.e2e.example .env.e2e    # rồi thay bằng giá trị ngẫu nhiên (file đã gitignore); E2E_DB_CONNECTION bắt buộc
npx playwright install chromium # lần đầu
npm run e2e                     # tự khởi động API + web, chạy xong tự tắt; npm run e2e:ui để xem từng bước
```

| Spec | Nội dung |
|---|---|
| `search-book-pay` | Khách lọc gia sư Toán → hồ sơ → đặt lịch → đăng nhập → khung trống tuần sau → giữ chỗ → VNPay giả lập → `/payments/result` thành công → Lịch học "Chờ xác nhận" → ví "Đang giữ" |
| `tutor-confirm` | Học viên trả tiền, gia sư xác nhận ở context khác ⇒ học viên nhận thông báo realtime |
| `chat` | Học viên nhắn, gia sư đang mở hội thoại thấy ngay qua SignalR |
| `smoke-a11y` | 14 trang chính × sáng/tối: tải được, console sạch, axe không có vi phạm `serious`/`critical` (WCAG 2.1 AA) |

Ghi chú: đăng nhập trong test đi thẳng qua API rồi nạp refresh token vào `localStorage` (giới hạn đăng nhập `/api/auth` được nới trong môi trường E2E; `/api/auth/refresh` có ngân sách riêng `RateLimiting:Refresh` nên giữ mặc định); trước mỗi luồng đặt lịch, test huỷ lịch chờ/đã xác nhận còn sót của học viên nên chạy lặp lại trên cùng CSDL được. Đang có server ở cổng E2E thì Playwright dùng lại (chỉ ngoài CI). Job `e2e` trên CI dùng service `pgvector/pgvector`, sinh mật khẩu/khoá ngẫu nhiên mỗi lần và tải `playwright-report/` lên khi lỗi (giữ 3 ngày). Kiểm "console sạch" bỏ qua dòng log 4xx tự động của trình duyệt (4xx hợp lệ app tự xử lý) nhưng vẫn tính phản hồi 5xx từ API.

### Lưu ý trên Windows
- **Smart App Control / App Control for Business** có thể chặn nạp DLL vừa build. Khi đó test báo lỗi `FileLoadException ... An Application Control policy has blocked this file`. Lỗi này do chính sách máy, không phải do code. Có hai cách:
  - tắt Smart App Control, hoặc đặt repo trong Dev Drive;
  - chạy test backend trong container Linux, giống CI (cần Docker Desktop; Testcontainers trong container tạo PostgreSQL "anh em" qua `/var/run/docker.sock`, gói NuGet được cache trong volume `tutorplatform-nuget`):
    ```bash
    backend/scripts/test-in-docker.sh                                          # mọi test trừ Category=AI
    backend/scripts/test-in-docker.sh --filter "FullyQualifiedName~Migration"  # tham số truyền tiếp cho dotnet test
    ```
- Phiên bản Node của web ghi trong `web/.nvmrc` (24). Dùng `nvm use` để chạy đúng phiên bản như CI.
