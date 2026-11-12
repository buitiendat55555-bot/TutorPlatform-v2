# Báo cáo audit bảo mật — Giai đoạn 8

Ngày: 2026-11-12. Nhánh `phase-8-hoan-thien-trien-khai` (mã đọc tại commit `1fa8837`; các commit web chạy song song sau đó không thuộc phạm vi). Người thực hiện: subagent `security-auditor` (chỉ đọc mã, không sửa mã sản phẩm).

## 1. Phạm vi

- OWASP Top 10 (2021) trên backend, web, mobile, hạ tầng; kiểm lại các checklist GĐ5/GĐ6/GĐ7 trong `docs/PROGRESS.md`.
- Trọng tâm phần mới của GĐ8: `ForwardedHeadersSetup` (giả mạo `X-Forwarded-For`, rate limit, `vnp_IpAddr`), `appsettings.Production.json`, `infra/Dockerfile.api`, `infra/Dockerfile.web`, `infra/docker-compose.yml`, `infra/tunnel/*` (Caddy + cloudflared), `.github/workflows/*` và `.github/dependabot.yml`, `render.yaml`, `web/build/pagesHeaders.ts` (CSP), endpoint `GET /api/admin/ai/overview`, sửa race tài liệu (advisory lock + migration `Phase8DocumentUniqueSha` có xoá dữ liệu), seed và `reset-demo`, ngăn trợ giảng trong phòng học, token hub qua query string, TURN, upload.
- Không đọc `.env` thật. Không in giá trị bí mật.

## 2. Kết quả quét tự động (số thật)

Tất cả chạy bằng Docker (máy dev bị Smart App Control chặn nhiều tệp thực thi).

| Công cụ | Lệnh | Kết quả |
|---|---|---|
| NuGet | container `mcr.microsoft.com/dotnet/sdk:10.0`: `dotnet restore backend/TutorPlatform.slnx && dotnet list backend/TutorPlatform.slnx package --vulnerable --include-transitive` | 7/7 project "has no vulnerable packages" (Api, Application, Domain, Infrastructure, AiEvalTests, IntegrationTests, UnitTests) |
| npm | `cd web && npm audit --omit=dev` | `found 0 vulnerabilities` |
| Pub (mobile) | `docker run ghcr.io/google/osv-scanner:latest scan source --lockfile /src/pubspec.lock` | 162 gói, `No issues found` |
| Bí mật trong lịch sử git | `docker run zricethezav/gitleaks:latest git /repo --redact` | 239 commit, ~14,47 MB; 8 phát hiện, **cả 8 là dương tính giả** (bảng dưới) |
| Image API | `docker build -f infra/Dockerfile.api -t tp-api-audit .` rồi `aquasec/trivy image --scanners vuln --severity CRITICAL,HIGH,MEDIUM tp-api-audit` | Ubuntu 24.04: 17 MEDIUM, 0 HIGH, 0 CRITICAL (chỉ 1 có bản vá: `perl-base` CVE-2026-82560 lên `5.38.2-3.2ubuntu0.7`); `TutorPlatform.Api.deps.json` và runtime .NET 10.0.15: 0 lỗ hổng |
| SHA của action | `git ls-remote --tags` cho 7 action đang ghim | Cả 7 SHA khớp đúng tag ghi ở chú thích (checkout v7.0.1, setup-dotnet v6.1.0, setup-node v7.1.0, setup-java v6.1.0, flutter-action v2.23.0, upload-artifact v7.0.2, download-artifact v8.0.2) |

Chi tiết gitleaks (đã kiểm từng mục, không in giá trị):

| Rule | Tệp:dòng | Commit | Đánh giá |
|---|---|---|---|
| generic-api-key ×3 | `web/.env.e2e.example:5-7` | `9918c869` | Giá trị giữ chỗ (chuỗi "đổi/thay..."); CI tự sinh ngẫu nhiên, không phải bí mật |
| generic-api-key ×2 | `backend/tests/TutorPlatform.IntegrationTests/Infrastructure/ApiFactory.cs:28`, `:36` | `a4d65bf7`, `5c6124da` | Khoá JWT và HashSecret VNPay chỉ dùng cho test (Testcontainers) |
| generic-api-key ×2 | `backend/tests/TutorPlatform.IntegrationTests/Seeding/StartupSeedingTests.cs:19`, `.../Seeding/SeedingTests.cs:20` | `1059eb52`, `f5feacae` | Mật khẩu admin giả trong test |
| generic-api-key | `backend/tests/TutorPlatform.IntegrationTests/Auth/PreAccountTakeoverTests.cs:121` | `1952539f` | Token giả trong test |

Tệp mẫu được track (`.env.example`, `infra/.env.production.example`, `infra/tunnel/.env.example`, `web/.env*.example`) chỉ có giá trị `CHANGE...` hoặc rỗng; `appsettings.json` để trống mọi khoá bí mật.

## 3. Tổng hợp

| Mức | Số lượng |
|---|---|
| Nghiêm trọng | 0 |
| Cao | 0 |
| Trung bình | 2 (1 chưa xác minh) |
| Thấp | 13 |

## 4. Phát hiện

### Nghiêm trọng
Không có.

### Cao
Không có.

### Trung bình

**M1. `appsettings.Production.json` bị `.gitignore` loại nên KHÔNG có trong repo; bản Render/CI chạy thiếu cấu hình production.**
- Tệp: `.gitignore:9` (`**/appsettings.Production.json`). `backend/src/TutorPlatform.Api/appsettings.Production.json` có trên máy nhưng `git check-ignore -v` xác nhận bị bỏ qua; commit `1357091` ghi "appsettings.Production.json không chứa bí mật" nhưng tệp không có trong commit đó.
- Hệ quả: image dựng từ git (Render `dockerContext: .`, job `images` của CI) không có tệp này, nên dùng mặc định của `appsettings.json`: `AI:WarmupOnStartup=true`, Whisper (`AI:Speech`) không bị tắt mềm, override log `Microsoft.EntityFrameworkCore`/`Microsoft.Hosting.Lifetime` khác dự kiến. Ba khoá quan trọng về an ninh (`ForwardedHeaders__Enabled`, `Database__MigrateOnStartup`, `Seed__Demo`) đã được `render.yaml:20-25` đặt lại bằng biến môi trường nên không mở lỗ hổng trực tiếp. Tuy vậy cấu hình production lệch giữa máy dev (image dựng từ thư mục làm việc CÓ tệp, đã kiểm `/app/appsettings.Production.json` có trong `tp-api-audit`) và bản deploy thật, khó phát hiện, và sẽ thành lỗ hổng nếu sau này thêm khoá an ninh vào tệp này. Whisper + warmup trên Render Free (RAM thấp) có thể làm API khởi động chậm hoặc hết bộ nhớ (chưa xác minh trên Render).
- Sửa: thêm `!backend/src/TutorPlatform.Api/appsettings.Production.json` vào `.gitignore` rồi commit tệp (đã kiểm: không chứa bí mật), hoặc chuyển các khoá đó sang `render.yaml`. Thêm một test khởi động với môi trường `Production` trong CI để bắt lệch cấu hình.

**M2 (chưa xác minh). `ForwardLimit=1` tin mục cuối của `X-Forwarded-For` khi chưa biết chuỗi proxy thật của Render.**
- Tệp: `backend/src/TutorPlatform.Api/Infrastructure/ForwardedHeadersSetup.cs:28-35`; được dùng ở `backend/src/TutorPlatform.Api/Infrastructure/RateLimiting.cs:565` và `:586` (phân vùng rate limit theo IP) và `backend/src/TutorPlatform.Api/Endpoints/PaymentEndpoints.cs:135` (IP client gửi sang `vnp_IpAddr`, `backend/src/TutorPlatform.Infrastructure/Payments/VnPayGateway.cs:69`).
- Phân tích: client giả mạo `X-Forwarded-For` chỉ chèn được các mục phía trước; mục cuối do proxy sát API ghi, nên thiết kế an toàn **nếu** proxy sát API ghi IP client thật. Nếu Render có nhiều tầng (edge rồi load balancer nội bộ) và tầng cuối ghi IP của tầng trước, mọi người dùng sẽ chung một `RemoteIpAddress`.
- Kịch bản khai thác (nếu giả định sai): kẻ tấn công gửi 10 request/phút vào `/api/auth/login` là hết ngân sách `RateLimiting:Auth` (10/60 s) của **toàn bộ** người dùng (DoS đăng nhập/đăng ký); ngân sách `Public` 120/phút cũng thành chung. `vnp_IpAddr` sai chỉ ảnh hưởng thông tin, không ảnh hưởng chữ ký HMAC.
- Sửa: sau lần deploy đầu, kiểm thực tế (log tạm `RemoteIpAddress` và header thô của một request rồi gỡ); nếu có nhiều tầng thì đặt `ForwardLimit` đúng số tầng hoặc đọc header mà Render ghi đè (client không giả được) theo tài liệu Render; giới hạn `KnownIPNetworks` nếu Render công bố dải IP. Ghi kết quả vào ADR 0015.

### Thấp

| # | Phát hiện | Tệp:dòng | Cách sửa |
|---|---|---|---|
| L1 | Thiếu `Cache-Control: no-store` cho dữ liệu riêng tư mới: `/api/ai` (hội thoại, tài liệu, quiz), `/api/admin/ai`, `/api/admin/users` không nằm trong danh sách. Rủi ro thấp (JSON không có validator nên ít bị cache heuristic) nhưng lệch với nguyên tắc đã áp cho chat và ví. | `backend/src/TutorPlatform.Api/Infrastructure/SecurityHeaders.cs:11-34` | Thêm ba tiền tố trên, hoặc mặc định no-store cho mọi `/api` trừ danh mục công khai. |
| L2 | Không có `.dockerignore` ở gốc repo (context của `Dockerfile.api` là gốc). `COPY backend backend` mang theo mọi tệp bị gitignore trên máy (đã thấy `appsettings.Production.json` và `uploads/` vào stage build). Nếu sau này có `appsettings.Development.json` chứa bí mật, `dotnet publish` sẽ chép vào `/app` của image dựng trên máy. | `infra/Dockerfile.api:12` | Tạo `.dockerignore` ở gốc loại `**/bin`, `**/obj`, `**/uploads`, `**/appsettings.Development.json`, `**/appsettings.Local.json`, `**/secrets.json`, `**/.env*`. |
| L3 | `AllowedHosts: "*"` ở production. Không thấy chỗ nào dựng URL từ Host (WebBaseUrl, Simulator BaseUrl lấy từ cấu hình), nên chỉ là phòng thủ chiều sâu. | `backend/src/TutorPlatform.Api/appsettings.json:24`, `appsettings.Production.json:12` | Đặt `AllowedHosts` bằng host Render qua biến môi trường. |
| L4 | API không gửi HSTS (TLS do Render kết thúc); web trên Pages đã có HSTS. | `backend/src/TutorPlatform.Api/Program.cs:41-51` | `app.UseHsts()` ngoài Development (sau `UseForwardedHeaders` để thấy scheme https). |
| L5 | APK release chưa dùng `--obfuscate --split-debug-info` (mục còn mở trong checklist GĐ6). | `.github/workflows/release-apk.yml:154` | Thêm hai cờ, lưu symbols làm artifact riêng (không đính vào Release công khai). |
| L6 | Image nền ghim theo tag, không theo digest; Dependabot chỉ theo dõi `docker-compose`, không theo dõi Dockerfile. | `infra/Dockerfile.api:6,28,37`; `infra/Dockerfile.web:4,14`; `.github/dependabot.yml` | Ghim `@sha256:...` (giữ tag ở chú thích); thêm ecosystem `docker` cho `/infra`. |
| L7 | Trivy: 17 MEDIUM trong gói hệ điều hành của `aspnet:10.0` (Ubuntu 24.04), 1 mục có bản vá (`perl-base`). | `infra/Dockerfile.api:37-38` | Dựng lại khi image nền cập nhật, hoặc `apt-get upgrade -y` trong stage `base`. |
| L8 | `deploy.yml` không dùng GitHub Environment có duyệt: mọi push vào `main` chạy migration lên Neon bằng chuỗi kết nối DIRECT. Repo một người nên rủi ro thấp. | `.github/workflows/deploy.yml:41-56` | Gắn `environment: production` (secrets đặt ở environment; bật required reviewer nếu có thêm cộng tác viên). |
| L9 | Caddy chuyển tiếp **mọi** đường dẫn Ollama khi có `X-Tunnel-Key`, gồm `/api/pull`, `/api/delete`, `/api/create`. Lộ khoá thì kẻ tấn công xoá/tải model, chiếm GPU của máy. | `infra/tunnel/Caddyfile:11-21` | Thêm matcher `path` chỉ cho `/api/chat`, `/api/embed`, `/api/embeddings`, `/api/tags`, `/api/show`, `/api/version`; còn lại 403. |
| L10 | Token hub trong query `access_token`: log của ứng dụng an toàn (Serilog request log chỉ ghi path; `Microsoft.AspNetCore` ở mức Warning nên dòng "Request starting" có query không được ghi; token query chỉ được nhận cho `/hubs`). Log HTTP của edge Render/Cloudflare có ghi query hay không: **chưa xác minh**. Token sống 15 phút. | `backend/src/TutorPlatform.Infrastructure/Identity/AuthServiceCollectionExtensions.cs:166-183` | Kiểm log HTTP của Render sau deploy; nếu có ghi query thì ghi nhận rủi ro hoặc đổi sang vé hub ngắn hạn dùng một lần. |
| L11 | TURN credential tĩnh: cấu hình mặc định chỉ có STUN nên hiện chưa có rủi ro; nếu thêm TURN với `Credential` tĩnh, mọi người vào phòng học đều nhận được và có thể dùng TURN làm relay mở. | `backend/src/TutorPlatform.Application/Classroom/ClassroomSettings.cs:7`, `backend/src/TutorPlatform.Api/appsettings.json:141-145` | Khi thêm TURN: dùng credential có hạn (TURN REST API, HMAC theo thời gian), chỉ phát cho người tham gia buổi học. |
| L12 | Bản demo cloud: lưu lượng tới Ollama đi qua Cloudflare Tunnel (TLS kết thúc ở Cloudflare), nên nội dung câu hỏi/tài liệu rời khỏi máy. Trái tinh thần "không gửi dữ liệu ra ngoài" của YEU-CAU (vẫn đúng với bản chạy máy). | `render.yaml:47-52`, `infra/tunnel/docker-compose.yml` | Ghi rõ trong ADR 0015 và báo cáo: offline tuyệt đối chỉ đúng với bản chạy máy; bản cloud là bản xem thử, chỉ dùng dữ liệu demo. |
| L13 | Tuỳ chọn Simulator ở production (`Payments__Simulator__AllowInNonDevelopment=true`) được gợi ý trong `render.yaml`: khi bật, ai cũng "thanh toán" bằng tiền giả, số dư ví gia sư tăng và có thể tạo yêu cầu rút. Đây là cờ cố ý, có rate limit, ẩn khỏi OpenAPI. | `render.yaml:37-39`; `backend/src/TutorPlatform.Infrastructure/Payments/PaymentOptions.cs:43-45` | Nếu bật: hiện rõ "tiền giả lập" trên giao diện và admin không duyệt chi rút tiền thật. Ưu tiên VNPay sandbox. |

Ghi chú khả dụng (không tính là phát hiện bảo mật): `AddDataProtection()` không lưu khoá bền (`backend/src/TutorPlatform.Infrastructure/Identity/AuthServiceCollectionExtensions.cs:28`), nên trên Render (đĩa tạm) mỗi lần khởi động lại, token tạo bằng Data Protection trước đó (vd. liên kết xác nhận email) hết hiệu lực. Tài khoản admin chỉ được tạo trong `DemoSeeder` (`backend/src/TutorPlatform.Infrastructure/Persistence/Seeding/DemoSeeder.cs:48`) trong khi `render.yaml` đặt `Seed__Demo=false` nhưng vẫn yêu cầu `Seed__AdminPassword`: cần kiểm lại cách có tài khoản admin trên bản cloud (chưa xác minh).

## 5. Đã kiểm, không có vấn đề

- **Workflow GitHub**: không có `pull_request_target`; `permissions: contents: read` ở cấp workflow, chỉ job `release` có `contents: write` và không chạm secrets keystore; mọi `checkout` có `persist-credentials: false`; mọi action ghim SHA đúng tag; không có biểu thức `github.*` nội suy trực tiếp vào `run:` (tên tag đi qua `env: TAG`); job `e2e` sinh mật khẩu/khoá ngẫu nhiên và che bằng `::add-mask::`; workflow deploy/release tự bỏ qua khi thiếu secrets (PR từ fork không nhận secrets); keystore giải mã ra `$RUNNER_TEMP` và bị xoá trong bước `always()`; actionlint chạy trong CI; Dependabot có `github-actions`, `nuget`, `npm`, `pub`.
- **Dockerfile.api**: chạy user `app` (đã kiểm `whoami` trong image là `app`), `uploads/` của máy không vào `/app`, image production không có curl, HEALTHCHECK không cần công cụ thêm, chuỗi kết nối giả chỉ dùng lúc thiết kế cho bundle migration. **Dockerfile.web**: nginx không root, có `nosniff`, `X-Frame-Options`, `Referrer-Policy`; `.dockerignore` riêng loại `web/.env*`.
- **docker-compose**: mọi cổng bind `127.0.0.1`; profile `app` bắt buộc đặt khoá JWT/mật khẩu (trống thì API dừng); Ollama không publish ra ngoài.
- **Tunnel**: `TUNNEL_SECRET`/`TUNNEL_TOKEN` bắt buộc (cú pháp `:?`), Caddy `admin off`, bỏ header `X-Tunnel-Key` trước khi tới Ollama, cổng tự kiểm chỉ bind loopback, không có tệp credentials thật trong repo; backend chỉ cho endpoint AI từ xa khi `AI:AllowRemoteEndpoint=true` kèm `EndpointHeaders` (GĐ7).
- **appsettings và render.yaml**: không có bí mật; Scalar/OpenAPI chỉ map khi Development/Testing (`backend/src/TutorPlatform.Api/Program.cs:53-57`); Simulator mặc định tắt ngoài Development (`PaymentOptions.cs:43-45`); CORS chỉ `WithOrigins` từ cấu hình, không `AllowCredentials`, không wildcard; `App:WebBaseUrl` buộc https ngoài Development; khoá JWT tối thiểu 32 byte (`JwtOptions.cs:16`), cố định HS256, kiểm issuer/audience/lifetime, access token 15 phút, refresh token 7 ngày xoay vòng (GĐ1).
- **ForwardedHeaders**: chỉ bật bằng cờ; đứng đầu pipeline; chỉ `XForwardedFor | XForwardedProto` (không tin `X-Forwarded-Host`); có integration test `ForwardedHeadersTests`. Chỉ còn rủi ro chuỗi proxy (M2).
- **CSP Cloudflare Pages** (`web/build/pagesHeaders.ts`): `script-src 'self'` không có `unsafe-inline`/`unsafe-eval` (JIT của zod đã tắt, commit `5d8d75e`), `object-src 'none'`, `base-uri 'self'`, `frame-ancestors 'none'`, `connect-src` đúng origin API và `wss`, `form-action` giới hạn VNPay sandbox, `upgrade-insecure-requests`, HSTS, `Permissions-Policy` cho camera/micro/chia sẻ màn hình; build từ chối `http:` ngoài localhost; có E2E `e2e:pages`. `style-src 'unsafe-inline'` chấp nhận được (Radix/sonner chèn style). `frame-src blob:` cho xem trước bằng cấp: blob lấy từ response có Content-Type đã nhận diện bằng magic bytes lúc tải lên, kèm `CSP: sandbox` và `nosniff` (`backend/src/TutorPlatform.Api/Infrastructure/FileResultExtensions.cs:17-57`); tài liệu blob kế thừa CSP của trang nên script inline không chạy được.
- **Admin AI overview** (`backend/src/TutorPlatform.Api/Endpoints/AdminAiEndpoints.cs`, `backend/src/TutorPlatform.Application/Admin/Ai/GetAiAdminOverview.cs`): nhóm `RequireAuthorization(Policies.Admin)`; `days` kiểm trong 1..30; truy vấn chỉ chiếu `CreatedAt/Status/TtftMs/OutputTokens` và đếm tài liệu theo trạng thái, không có nội dung, tiêu đề, id người dùng hay địa chỉ máy chủ AI.
- **Race tài liệu**: `pg_advisory_xact_lock(hashtextextended(...))` qua `ExecuteSqlAsync` có tham số (không nối chuỗi SQL), bắt buộc chạy trong giao dịch (hợp với Neon pooler chế độ transaction); unique `(owner_id, booking_id, sha256)` theo từng chủ nên không gộp dữ liệu giữa người dùng. Migration `Phase8DocumentUniqueSha` chỉ xoá bản trùng của **cùng chủ và cùng buổi**, giữ bản cũ nhất, dời chunk Ready và trỏ lại `ai_study_items`; có test `DocumentDedupeMigrationTests`. Thay đổi schema bằng migration EF, không `ExecuteSqlRaw` lúc khởi động.
- **Seed và reset-demo**: không nhúng mật khẩu (đọc `Seed:AdminPassword`/`Seed:DemoPassword` từ user-secrets hoặc biến môi trường, thiếu thì bỏ qua); `infra/scripts/reset-demo.sh`/`.ps1` chỉ tác động CSDL trong container compose, hỏi xác nhận "reset", không đọc `.env`.
- **Ngăn trợ giảng phòng học**: dùng hội thoại riêng của người dùng (danh sách lọc theo chủ ở server); tạo hội thoại gắn `bookingId` kiểm người gọi là học viên hoặc gia sư của buổi (`backend/src/TutorPlatform.Application/Ai/Conversations/AiConversations.cs:86-99`, trả 404 nếu không phải), chống IDOR; RAG lọc quyền trước top-k (GĐ7).
- **Upload**: giới hạn body theo endpoint (`RequestBodyLimit.cs`: bằng cấp, đính kèm chat, tài liệu AI 10 MB, ghi âm 2,5 MB), nhận diện loại bằng magic bytes (`FileSignature`, `ChatFileSignature`, `DocumentSignature`), tên lưu ngẫu nhiên, trả về `attachment` kèm `CSP: sandbox` và `nosniff`.
- **Hub**: token query chỉ nhận cho `/hubs` và khi không có header Authorization; fallback policy bắt đăng nhập cho mọi endpoint không khai báo `AllowAnonymous`.
- **Mobile**: `allowBackup=false`; `networkSecurityConfig` (cho cleartext) chỉ có ở manifest `debug`; LogInterceptor chỉ bật khi `kDebugMode` và tắt header/body; `env.dart` buộc https ở release; APK release ký bằng keystore từ secrets.
- **Health**: `/health/ready` chỉ trả tên và trạng thái check, không lộ chuỗi kết nối hay exception.
- **Phụ thuộc**: NuGet, npm, pub và runtime .NET trong image: 0 lỗ hổng đã biết tại ngày quét.

## 6. Giới hạn của lần audit

- Chưa có môi trường Render/Neon thật nên M2, L10 và hành vi Whisper/warmup trên Render chưa kiểm được.
- Chưa chạy DAST (vd. OWASP ZAP) lên API đang chạy; chưa quét image web (nginx) bằng trivy.
- gitleaks dùng bộ quy tắc mặc định; bí mật có định dạng lạ có thể lọt.

## 7. Kết luận

Không có mục Nghiêm trọng hay Cao, đạt tiêu chí bảo mật của Task 9. Nên sửa M1 trước khi deploy (một dòng `.gitignore` và commit tệp) và kiểm M2 ngay sau lần deploy đầu.
