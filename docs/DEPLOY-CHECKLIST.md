# Checklist triển khai bản demo công khai

Repo đã ở trạng thái "chỉ còn điền khoá là deploy được": đủ `render.yaml`, `infra/Dockerfile.api` (target `production`, `migrate`, `offline`), `infra/.env.production.example`, `infra/tunnel/`, `.github/workflows/{ci,deploy,release-apk}.yml`, `web/public/_redirects` và `dist/_headers` sinh lúc build. Việc còn lại cần **tài khoản và khoá của bạn**, nên tài liệu này liệt kê từng thứ phải tạo, khoá nào cần lấy, và dán vào đâu. Bản thân việc điền khoá chưa được làm và chưa được kiểm trên cloud thật.

Nguyên tắc: buổi bảo vệ chạy hoàn toàn trên máy ([HUONG-DAN-CHAY.md](HUONG-DAN-CHAY.md)); bản cloud chỉ là bản xem thử công khai. Không dán khoá thật vào repo, vào tài liệu hay vào chat. Mọi tên biến dưới đây lấy từ `appsettings.json`, `appsettings.Production.json`, `render.yaml`, `infra/.env.production.example`, `.github/workflows/*.yml`; tên có dấu `__` là cách .NET viết dấu `:` trong biến môi trường. Số liệu về hạn mức gói miễn phí (1 GB Neon, 750 giờ Render...) lấy từ skill `deploy-mien-phi`, **chưa kiểm lại trên trang giá**: hãy xem trang giá chính thức và ghi ngày kiểm vào ADR trước khi dựa vào.

## Giới hạn của bản cloud (nói thẳng khi bảo vệ)

| Giới hạn | Hệ quả |
|---|---|
| Render Free ngủ sau 15 phút không có request, khởi động nguội mất khoảng 1 phút | mở `/health` để đánh thức trước khi demo; job nền (nhắc lịch, giải ngân, hết hạn) chỉ chạy khi API đang thức, logic dựa vào trạng thái trong DB nên chạy bù khi thức dậy |
| Đĩa Render là đĩa tạm | tệp tải lên (bằng cấp, tệp chat, tài liệu AI) **mất khi khởi động lại**; chưa có `IFileStorage` bản Cloudinary nên chưa khắc phục được |
| Neon Free tự ngủ khi không dùng | truy vấn đầu tiên chậm vài giây |
| Trợ giảng AI chạy trên máy nhà qua Cloudflare Tunnel | máy tắt hoặc Ollama tắt thì API báo trợ giảng ngoại tuyến (các chức năng khác vẫn chạy); độ trễ cao hơn số đo cục bộ; TTFT dưới 3 giây vốn chưa đạt trên máy dev ([ADR 0014](adr/0014-model-va-phan-cung.md)) |
| Thanh toán là sandbox VNPay hoặc cổng giả lập | tiền giả; khi dùng cổng giả lập công khai, admin không duyệt được rút tiền (409 `withdrawal.simulated_funds`) |
| Chưa có Cloudinary, Sentry, FCM trong mã | `CLOUDINARY_URL`, `SENTRY_DSN` trong `.env.example` hiện chưa được dùng; push di động là `NoOpPushSender` |
| Trạng thái realtime (presence, bảng trắng) nằm trong bộ nhớ | chỉ đúng với 1 instance; Render Free chạy 1 instance nên ổn, nhiều instance cần Redis backplane |
| SSE (luồng trả lời AI) qua proxy có thể bị đệm | chưa kiểm trên Render thật; kiểm khi deploy lần đầu |
| Video WebRTC chỉ có STUN công cộng | một số mạng không gọi P2P được, dùng link Jitsi dự phòng; chưa thử với camera/mic thật qua NAT/TURN |
| Chưa thử tài khoản VNPay sandbox thật | mới kiểm bằng test IPN giả lập và cổng giả lập |

## Thứ tự làm đề xuất

1. Secrets và variables của GitHub để trống vẫn cho CI xanh (workflow tự bỏ qua), nên có thể làm từng mục một.
2. Thứ tự gợi ý: Neon (1) → Render, chưa có AI và thanh toán thật (2) → kiểm `/health` và đăng nhập → Cloudflare Pages (3) → VNPay (4) → Cloudflare Tunnel (5) → email Brevo (6) → GitHub secrets, tức migration + deploy tự động (7) → keystore, APK (9).

## 1. Neon (PostgreSQL + pgvector)

Tạo tại https://neon.tech (không cần thẻ). Vùng Singapore (gần Việt Nam nhất).

| Việc | Chi tiết |
|---|---|
| Tạo project, database `tutorplatform`, role ứng dụng | ghi lại host, tên database, user, mật khẩu |
| Bật extension | `vector` (cần phiên bản 0.8 trở lên, kiểm bằng `SELECT extversion FROM pg_extension WHERE extname='vector';`) và `btree_gist` (migration `Phase2TutorBusiness` dùng cho exclusion constraint chống đặt trùng). Migration có `CREATE EXTENSION`, nhưng nếu role không đủ quyền thì tự chạy `CREATE EXTENSION IF NOT EXISTS vector; CREATE EXTENSION IF NOT EXISTS btree_gist;` bằng role chủ sở hữu |
| Chuỗi kết nối **pooled** (host có `-pooler`) | dán vào Render: `ConnectionStrings__Default` |
| Chuỗi kết nối **direct** (host không có `-pooler`) | dán vào GitHub secret `NEON_DIRECT_CONNECTION` (chỉ dùng cho migration bundle) |

Dạng chuỗi Npgsql (Neon hiển thị dạng URL `postgresql://...`, phải đổi sang dạng khoá-giá trị): `Host=<host>;Database=tutorplatform;Username=<user>;Password=<mật khẩu>;SSL Mode=Require`. Khoá cấu hình là `ConnectionStrings:Default`.

Kiểm: sau khi deploy lần đầu, API khởi động không báo lỗi bảng thiếu (production đặt `Database:MigrateOnStartup=false` nên migration phải áp bằng bundle, xem bước 7).

## 2. Render (backend API)

Tạo tại https://render.com. Dashboard, New, **Blueprint**, chọn repo: Render đọc `render.yaml` (service `tutorplatform-api`, gói Free, vùng Singapore, build từ `infra/Dockerfile.api`, health check `/health`, auto deploy tắt vì việc deploy do GitHub Actions gọi).

Biến đã có sẵn giá trị trong `render.yaml`: `ASPNETCORE_ENVIRONMENT=Production`, `ForwardedHeaders__Enabled=true`, `Database__MigrateOnStartup=false`, `Seed__Demo=false`, `AI__AllowRemoteEndpoint=true`, `Smtp__Port=587`. Cổng do Render đặt (`PORT=10000`), Dockerfile đọc biến này.

Biến phải điền tay trên Dashboard (`sync: false`):

| Biến | Lấy ở đâu / giá trị |
|---|---|
| `ConnectionStrings__Default` | Neon, chuỗi pooled (bước 1) |
| `Jwt__SigningKey` | tự sinh: `openssl rand -base64 48` (ít nhất 32 ký tự; thiếu thì API không chạy) |
| `Seed__AdminEmail`, `Seed__AdminPassword` | admin đầu tiên, tạo lúc khởi động khi CẢ HAI có giá trị (độc lập với `Seed__Demo`, idempotent, không ghi mật khẩu vào log). Email nên đổi khỏi mặc định `admin@tutorplatform.local`; mật khẩu tự đặt mạnh |
| `AllowedHosts` | host của API, vd. `tutorplatform-api.onrender.com` (nhiều host: ngăn bằng `;`). Bỏ trống = `*`. Nếu sau deploy health check bị 400 thì thêm host mà Render dùng |
| `App__WebBaseUrl` | origin của web trên Cloudflare Pages, dạng `https://<ten>.pages.dev`, **chỉ scheme + host** (validator từ chối http, path, query ngoài Development) |
| `Cors__AllowedOrigins__0` | cùng origin với `App__WebBaseUrl` |
| `Payments__Provider` | `VnPay` (mục 4) hoặc `Simulated` kèm `Payments__Simulator__AllowInNonDevelopment=true` và `Payments__Simulator__BaseUrl=https://<ten>.onrender.com` (tiền giả lập) |
| `VnPay__TmnCode`, `VnPay__HashSecret`, `VnPay__ReturnUrl` | VNPay (mục 4) |
| `AI__Endpoint`, `AI__EndpointHeaders__X-Tunnel-Key` | Cloudflare Tunnel (mục 5); bỏ trống thì AI ngoại tuyến, phần còn lại vẫn chạy |
| `Smtp__Host`, `Smtp__User`, `Smtp__Password`, `Smtp__From` | Brevo (mục 6) |

Muốn bản công khai có sẵn tài khoản demo: thêm `Seed__Demo=true` (ghi đè giá trị `false`) và `Seed__DemoPassword` (mật khẩu ngẫu nhiên của bạn). Danh sách tài khoản demo ở [../README.md](../README.md). Lưu ý dữ liệu demo dùng thời gian tương đối theo lúc seed.

Lấy **Deploy Hook**: Render, service, Settings, Deploy Hook, sao chép URL. Dán vào GitHub secret `RENDER_DEPLOY_HOOK_URL` (bước GitHub bên dưới).

Kiểm: mở `https://<ten>.onrender.com/health` trả 200. Tài liệu API (`/scalar`) chỉ có ở Development, production không bật.

## 3. Cloudflare Pages (web)

Tạo tại https://dash.cloudflare.com, Workers & Pages, Create, Pages, Connect to Git.

| Mục | Giá trị |
|---|---|
| Root directory | `web` |
| Build command | `npm ci && npm run build` |
| Build output directory | `dist` |
| `NODE_VERSION` | `24` (theo `web/.nvmrc`) |
| `VITE_API_BASE_URL` | `https://<ten>.onrender.com` (**bắt buộc**, phải https; thiếu thì bản build lỗi ngay; CSP trong `dist/_headers` chỉ cho phép đúng origin này và `wss://` cùng host; đổi API thì build lại) |
| `VITE_GOOGLE_CLIENT_ID` | tuỳ chọn, xem mục Google bên dưới |

Biến `VITE_*` được nhúng vào JS công khai nên không bao giờ đặt khoá bí mật ở đây. Mẫu: `web/.env.production.example`. `_headers` (CSP, Referrer-Policy, Permissions-Policy cho camera/micro phòng học, `form-action` cho VNPay) do bước build sinh ra; `_redirects` không có quy tắc catch-all (cố ý, giải thích trong tệp).

Kiểm: mở trang, đăng nhập bằng tài khoản admin vừa seed; mở DevTools xem không có lỗi CSP.

## 4. VNPay sandbox

Đăng ký merchant sandbox tại https://sandbox.vnpayment.vn/devreg/. Lấy:

| Khoá | Dán vào |
|---|---|
| Mã website (`TmnCode`) | Render `VnPay__TmnCode` |
| Khoá bí mật (`HashSecret`) | Render `VnPay__HashSecret` |
| Return URL | Render `VnPay__ReturnUrl` = `https://<ten>.onrender.com/api/payments/vnpay/return` |
| IPN URL | khai báo trong trang quản trị merchant sandbox: `https://<ten>.onrender.com/api/payments/vnpay/ipn` (VNPay gọi từ Internet nên cần URL công khai) |

Đặt thêm `Payments__Provider=VnPay`. Thiếu `TmnCode`/`HashSecret`/`ReturnUrl` thì API không khởi động khi chọn VnPay. Render Free đang ngủ có thể làm IPN đầu tiên đến chậm hoặc lỡ: VNPay sẽ gọi lại, và handler IPN idempotent ([ADR 0007](adr/0007-thanh-toan-truoc-va-cong-gia-lap.md)). Chưa từng thử với tài khoản sandbox thật.

## 5. Cloudflare Tunnel (đưa Ollama trên máy nhà ra cho API cloud)

Cần tài khoản Cloudflare (miễn phí) và một tên miền nằm trong Cloudflare nếu dùng tunnel có tên. Luồng: API (Render) gọi `https://ollama.<domain>`, qua Cloudflare Tunnel, tới Caddy (kiểm header `X-Tunnel-Key`, thiếu thì 401), tới Ollama trên máy. **Không** để Ollama mở thẳng ra Internet. Chi tiết: `infra/tunnel/README.md`.

| Việc | Chi tiết |
|---|---|
| Sinh bí mật dùng chung | `openssl rand -hex 32` |
| Tạo tunnel | Cloudflare Zero Trust, Networks, Tunnels; public hostname trỏ tới `http://caddy:8080`; lấy token của tunnel |
| `infra/tunnel/.env` (đã gitignore, sao chép từ `.env.example`) | `TUNNEL_SECRET` = chuỗi vừa sinh; `TUNNEL_TOKEN` = token của tunnel |
| Chạy | `cd infra/tunnel && docker compose up -d` |
| Tự kiểm | `curl -i http://127.0.0.1:8088/api/tags` trả 401; thêm `-H "X-Tunnel-Key: <TUNNEL_SECRET>"` thì 200 khi Ollama chạy |
| Render | `AI__Endpoint=https://ollama.<domain>`, `AI__EndpointHeaders__X-Tunnel-Key=<TUNNEL_SECRET>` (`AI__AllowRemoteEndpoint=true` đã đặt sẵn) |

Đổi `TUNNEL_SECRET` định kỳ (đổi cả hai nơi). Máy nhà phải bật Ollama và Docker trong suốt buổi demo công khai.

## 6. Brevo (email)

Tạo tại https://www.brevo.com, vào SMTP & API, tạo **SMTP key**. Mã dùng SMTP, không dùng API key, nên `BREVO_API_KEY` trong `.env.example` hiện chưa được dùng.

| Biến Render | Giá trị |
|---|---|
| `Smtp__Host` | `smtp-relay.brevo.com` |
| `Smtp__Port` | `587` (STARTTLS tự động; đã đặt sẵn) |
| `Smtp__User` | địa chỉ đăng nhập SMTP của Brevo |
| `Smtp__Password` | SMTP key vừa tạo |
| `Smtp__From` | địa chỉ người gửi đã xác minh trên Brevo |

Mã đã kiểm: máy chủ không phải `localhost`/`mailpit` bắt buộc đủ `Smtp__User`, `Smtp__Password`, `Smtp__From` (khác địa chỉ mặc định cục bộ) và cổng khác 25, nếu không API không khởi động; kết nối luôn STARTTLS bắt buộc (không hạ cấp xuống không mã hoá), mail đi qua hàng đợi nền, lỗi tạm thời thử lại tối đa 3 lần, log không chứa mật khẩu/người nhận. Kiểm bằng `POST /api/admin/email/test` (xem `docs/VIEC-CUA-TOI.md` mục 6).

Không có email thật thì xác nhận tài khoản và quên mật khẩu không hoạt động trên cloud (dev dùng Mailpit). Có thể tạo sẵn tài khoản bằng seed demo (đã xác nhận email).

## 7. GitHub (Actions secrets và variables)

Repo, Settings, Secrets and variables, Actions.

| Loại | Tên | Giá trị | Dùng bởi |
|---|---|---|---|
| Secret | `NEON_DIRECT_CONNECTION` | chuỗi Npgsql **direct** (bước 1) | `deploy.yml`, job migration |
| Secret | `RENDER_DEPLOY_HOOK_URL` | Deploy Hook (bước 2) | `deploy.yml` |
| Variable | `API_HEALTH_URL` | `https://<ten>.onrender.com/health` | `deploy.yml`, kiểm sau deploy (thử tối đa 10 phút) |
| Secret | `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS`, `ANDROID_KEY_PASSWORD` | keystore (bước 9) | `release-apk.yml` |
| Variable | `API_BASE_URL` | `https://<ten>.onrender.com` (https) | `release-apk.yml` |

Đặt secret qua giao diện, hoặc `gh secret set NEON_DIRECT_CONNECTION` rồi dán giá trị khi được hỏi (đừng đưa giá trị vào dòng lệnh để tránh lưu vào lịch sử shell).

Cách hoạt động: `deploy.yml` chạy khi push `main` (hoặc bấm tay): `preflight` kiểm secret nào có; `migrate` dựng `infra/Dockerfile.api --target migrate` rồi chạy bundle với `NEON_DIRECT_CONNECTION`; `deploy-api` gọi Deploy Hook và chờ `/health`. Thiếu secret thì bước tương ứng **tự bỏ qua** (workflow vẫn xanh); migration thất bại thì **không** deploy. Web do Cloudflare Pages tự build từ repo, không đi qua workflow này.

## 8. Google Client ID (tuỳ chọn, hiện chưa dùng được đầy đủ)

Backend có `POST /api/auth/google`, bật khi đặt `Auth__Google__ClientIds__0` (OAuth Client ID loại Web tạo ở Google Cloud Console, Credentials). Web có khai báo biến `VITE_GOOGLE_CLIENT_ID` nhưng **chưa có nút "Tiếp tục với Google"** (PROGRESS ghi Google login chưa làm ở web), mobile cũng chưa có. Bỏ qua mục này trừ khi bạn muốn làm thêm tính năng.

## 9. Keystore Android (ký APK phát hành)

Tạo keystore **ngoài repo**, sao lưu ở nơi an toàn (mất keystore thì không cập nhật được app đã cài):

```bash
keytool -genkey -v -keystore tutorplatform-release.jks -alias tutorplatform -keyalg RSA -keysize 2048 -validity 10000
base64 -w0 tutorplatform-release.jks      # dán kết quả vào ANDROID_KEYSTORE_BASE64
```

| Secret | Giá trị |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | nội dung base64 của tệp `.jks` |
| `ANDROID_KEYSTORE_PASSWORD` | mật khẩu keystore bạn đã nhập |
| `ANDROID_KEY_ALIAS` | `tutorplatform` (hoặc alias bạn chọn) |
| `ANDROID_KEY_PASSWORD` | mật khẩu khoá |

Phát hành: `git tag v1.0.0 && git push origin v1.0.0` (đây là thao tác của bạn). `release-apk.yml` kiểm đủ secret + `API_BASE_URL` https, build `flutter build apk --release --dart-define=API_BASE_URL=...`, tạo Release gồm `tutorplatform-<tag>.apk` và `.sha256`. Build cục bộ: xem [HUONG-DAN-CHAY.md](HUONG-DAN-CHAY.md) mục 6. Bản release bắt buộc HTTPS; chưa có FCM nên không có thông báo đẩy khi ứng dụng đóng.

## 10. Dịch vụ ngoài: đã có mã (tắt mặc định) và chưa có mã

Biến môi trường, cách lấy khoá và cách tự kiểm của Cloudinary, FCM, TURN, Brevo nằm ở `docs/VIEC-CUA-TOI.md` mục 6 (ADR 0019). Tất cả mặc định TẮT; bật mà sai cấu hình thì API không khởi động.

| Dịch vụ | Trạng thái | Việc còn lại |
|---|---|---|
| Cloudinary | có `CloudinaryFileStorage` (`Storage__Provider=Cloudinary` + `CLOUDINARY_URL`), test bằng HTTP giả; **chưa chạy với Cloudinary thật** | lấy `CLOUDINARY_URL`, bật trên Render, tự kiểm theo mục 6.3; tệp cũ trên đĩa không tự chuyển |
| Firebase Cloud Messaging | có `FcmPushSender`, bảng `device_tokens` (migration `AddDeviceTokens`), `PUT/DELETE /api/devices/push-token`; **chưa gửi thử tới FCM thật** | tạo project Firebase, đặt `Push__Provider=Fcm` + tài khoản dịch vụ; **áp migration `AddDeviceTokens` lên Neon trước khi chạy API mới**; phía mobile chưa tích hợp `firebase_messaging`/`google-services.json` |
| TURN | có phát credential ngắn hạn trong `GET /api/classroom/sessions/{id}` (`Classroom__Turn__*`); web đã dùng `iceServers` của API | dựng coturn với `use-auth-secret` (hoặc để tắt, còn STUN + link Jitsi) |
| Sentry | chưa tích hợp; `SENTRY_DSN` chưa được đọc | tạo project Sentry, lấy DSN, thêm SDK vào backend và Flutter |

## 11. Chỗ sai trong skill `deploy-mien-phi` (bạn tự sửa; agent không được sửa `.claude/`)

Skill nằm ở `.claude/skills/deploy-mien-phi/SKILL.md`. Các chỗ lệch so với mã và tệp cấu hình thật:

| Trong skill | Đúng là | Ghi chú |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `ConnectionStrings__Default` | khoá trong `appsettings.json` là `ConnectionStrings:Default` |
| Deploy từ `backend/Dockerfile` | `infra/Dockerfile.api` | `render.yaml` đặt `dockerfilePath: ./infra/Dockerfile.api`, `dockerContext: .` (gốc repo) |
| "Backend đọc header bí mật qua `AI:ApiKeyHeader`" | `AI__EndpointHeaders__X-Tunnel-Key`, kèm `AI__AllowRemoteEndpoint=true` | không có khoá `AI:ApiKeyHeader` trong mã |
| `cloudflared tunnel --url http://localhost:11434` | Caddy đứng trước Ollama (`infra/tunnel/`) | lệnh trong skill đưa Ollama ra thẳng Internet, trái với thiết kế |
| `_redirects` với `/* /index.html 200` | **không** có catch-all | theo tài liệu Pages quy tắc `_redirects` áp cả khi có tệp tĩnh khớp, có thể trả `index.html` thay cho `/assets/*.js`; Pages tự fallback SPA khi không có `404.html` (xem `web/public/_redirects`) |
| "Migration bundle trong CI hoặc `MigrateOnStartup=true`" | bundle chạy ở `deploy.yml`, production để `Database__MigrateOnStartup=false` | dùng `infra/Dockerfile.api --target migrate` |
| "Brevo Free cho email" (ngầm hiểu API key) | SMTP: `Smtp__Host/Port/User/Password/From` | `BREVO_API_KEY` chưa được dùng |
| Cloudinary/FCM như mục "Dịch vụ phụ" | đã có mã, bật bằng biến môi trường; Sentry chưa có mã | xem mục 10 |
| "Bật CORS cho domain Cloudflare Pages" | `Cors__AllowedOrigins__0` và `App__WebBaseUrl` | cả hai phải là origin https của web |

## 12. Việc cần bạn xác nhận hoặc cung cấp

### 12.1 Áp migration `Phase8DocumentUniqueSha` lên CSDL dev

Migration này gộp tài liệu AI trùng (cùng chủ, cùng buổi học, cùng SHA-256; giữ bản cũ nhất, dời đoạn sang bản giữ lại, xoá bản trùng) rồi tạo chỉ mục duy nhất. Nó **xoá dòng** trong `learning_documents` của CSDL dev nếu có trùng, nên cần bạn đồng ý trước; tệp vật lý của bản trùng thành tệp mồ côi (vô hại). Kiểm trước nếu có trùng:

```bash
docker compose -f infra/docker-compose.yml exec postgres psql -U postgres -d tutorplatform -c "SELECT owner_id, booking_id, sha256, count(*) FROM learning_documents GROUP BY 1,2,3 HAVING count(*) > 1;"
```

Áp migration (qua Docker vì Smart App Control có thể chặn DLL; cần compose dev đang chạy; thay mật khẩu bằng `POSTGRES_PASSWORD` của bạn, mặc định dev là giá trị trong `.env.example`):

```bash
docker build -f infra/Dockerfile.api --target migrate -t tutorplatform-migrate .
docker run --rm --network tutorplatform_default tutorplatform-migrate \
  --connection "Host=postgres;Port=5432;Database=tutorplatform;Username=postgres;Password=<POSTGRES_PASSWORD>"
```

Bundle áp mọi migration còn thiếu, chạy lại không hại. Cách khác: chạy API với profile `http` (`Database__MigrateOnStartup=true`) sẽ tự áp khi khởi động. Sao lưu CSDL dev nếu có dữ liệu quan trọng (`pg_dump`).

### 12.2 Biểu mẫu báo cáo của trường

Thư mục `docs/bieu-mau/` chưa tồn tại. Cần bạn đưa file hướng dẫn viết đồ án chuyên ngành của trường (định dạng, mục lục bắt buộc, cỡ chữ, trích dẫn) thì mới xuất được báo cáo Word đúng mẫu. Bản nháp chương trong `docs/bao-cao/` (nếu có) chưa xuất Word.

### 12.3 Mẫu giọng nói thật

`ai/eval/audio/cau-hoi-mau.wav` không có giọng người (văn bản nhận dạng rỗng), nên độ chính xác tiếng Việt của Whisper `base` **chưa đo được**. Cần bạn thu một đoạn đọc câu hỏi tiếng Việt (WAV hoặc định dạng backend nhận, vài giây, môi trường yên tĩnh) để thay file này và đo lại.

### 12.4 Việc chỉ bạn làm được

- Tắt Wi-Fi thật và chạy demo AI (lớp c của bằng chứng offline), chụp ảnh vào `docs/screenshots/phase-7/`.
- Thu số đo TTFT trên máy có GPU 8 GB nếu muốn chứng minh mục tiêu dưới 3 giây (máy dev 4 GB chưa đạt).
- Push nhánh, mở PR, merge, đẩy tag `v*` để phát hành APK.

## 13. Kiểm sau lần deploy đầu

Các mục audit GĐ8 (`docs/security-audit-phase-8.md`) chưa kiểm được vì chưa có môi trường thật. Làm ngay sau lần deploy đầu và ghi kết quả vào ADR 0015.

- [ ] **ForwardLimit theo số tầng proxy của Render (M2).** `ForwardedHeadersSetup` đang đặt `ForwardLimit=1`. Gửi vài request từ hai mạng khác nhau (kèm `X-Forwarded-For` giả) và xem `RemoteIpAddress` thực nhận (log tạm rồi gỡ). Nếu mọi người dùng cùng một IP thì rate limit `Auth` (10 yêu cầu/60 s) thành dùng chung, kẻ tấn công làm hết ngân sách đăng nhập của tất cả. Khi đó đặt `ForwardLimit` đúng số tầng hoặc đọc header mà Render ghi đè theo tài liệu Render.
- [ ] **Log truy cập ở edge có ghi `access_token` không (L10).** Hub SignalR nhận token qua query `?access_token=`. Xem log HTTP của Render (và Cloudflare nếu có) xem query có bị ghi. Nếu có: chấp nhận rủi ro (token sống 15 phút) hoặc đổi sang vé hub ngắn hạn dùng một lần.
- [ ] **TURN (L11).** Mã đã có: bật `Classroom__Turn__*` thì API phát credential TURN REST ngắn hạn (HMAC theo thời gian, TTL ≤ 1 giờ) chỉ cho học viên/gia sư của buổi học, không dùng `Credential` tĩnh. Mặc định vẫn chỉ STUN. Kiểm thật khi dựng coturn (VIEC-CUA-TOI mục 6.3).
- [ ] **Dữ liệu AI qua Cloudflare Tunnel (L12).** Trên bản cloud, câu hỏi và tài liệu đi qua Cloudflare (TLS kết thúc ở đó) nên rời khỏi máy; lời hứa "không gửi dữ liệu ra ngoài" chỉ đúng với bản chạy trên máy. Nói rõ khi bảo vệ và chỉ dùng dữ liệu demo.
- [ ] **Simulator thanh toán (L13).** Nếu bật `Payments__Simulator__AllowInNonDevelopment=true`: giao diện phải ghi rõ "tiền giả lập" và không duyệt chi rút tiền thật. Ưu tiên VNPay sandbox.
- [ ] **Tài khoản admin.** Đăng nhập bằng `Seed__AdminEmail`/`Seed__AdminPassword` vừa đặt; log khởi động có dòng "Bootstrap admin" ở lần đầu. Sau đó có thể xoá `Seed__AdminPassword` khỏi Dashboard (tài khoản đã tạo, giữ nguyên).
- [ ] **AllowedHosts.** `curl -i -H "Host: khac.example" https://<ten>.onrender.com/health` phải 400 sau khi đặt `AllowedHosts`; `/health` bằng host thật vẫn 200.

## 14. Bật refresh cookie (tuỳ chọn, mặc định TẮT)

Refresh token của web chuyển từ `localStorage` sang cookie HttpOnly `tp_rt` (ADR 0017, phần B). Mobile không đổi (không gửi `X-Client: web`). **Chỉ bật khi web và API cùng site** (domain tuỳ chỉnh); với `*.pages.dev` + `*.onrender.com` nên giữ tắt.

- [ ] Render: `Auth__RefreshCookie__Enabled=true`.
- [ ] **CẢNH BÁO cross-site**: Cloudflare Pages (`*.pages.dev`) và Render (`*.onrender.com`) là **cross-site** (khác site đăng ký). Cookie refresh BẮT BUỘC `SameSite=None; Secure`; với `Lax`/`Strict` trình duyệt **không gửi cookie trong XHR/fetch cross-site** ⇒ refresh luôn 401 và người dùng bị đăng xuất sau 15 phút. Chỉ dùng `Lax` khi web và API cùng site (domain tuỳ chỉnh, `Domain=.example.com`).
- [ ] Render: `Auth__RefreshCookie__SameSite` = `Lax` nếu cùng site (kèm `Auth__RefreshCookie__Domain=.example.com`); `None` nếu buộc phải cross-site (Secure tự bật ngoài Development).
- [ ] Render: `Cors__AllowedOrigins__0=https://<origin web chính xác>` (không `*`, không dấu `/` cuối). Thiếu/sai ⇒ API không khởi động hoặc refresh/logout trả 403 `auth.cookie_request_rejected`.
- [ ] Cloudflare Pages: `VITE_REFRESH_COOKIE=true` rồi **build lại** (biến build, nhúng vào JS). CSP `connect-src` không cần đổi.
- [ ] Kiểm: đăng nhập → DevTools thấy cookie `tp_rt` (HttpOnly, Path `/api/auth`), `localStorage` không có `tp.rt`; tải lại trang vẫn đăng nhập; đăng xuất ⇒ cookie bị xoá. Thử trên Safari và Firefox.
- Đánh đổi: cross-site ⇒ `SameSite=None` là cookie bên thứ ba, Safari (ITP)/Firefox chặn nghiêm ngặt/Chrome hạn chế ⇒ tải lại có thể mất phiên im lặng. Được: XSS không lấy được refresh token để dùng từ máy khác (vẫn dùng được phiên khi trang còn mở). Tắt lại: bỏ cả hai biến và build lại web (người dùng phải đăng nhập lại).
