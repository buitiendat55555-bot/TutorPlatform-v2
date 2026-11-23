# Nhật ký tiến độ

Tóm tắt kết quả từng giai đoạn (chi tiết kế hoạch ở `docs/plans/phase-N.md`, quyết định kiến trúc ở `docs/adr/`).

## Giai đoạn 2 — Nghiệp vụ gia sư (☑ 2026-11-05)

**Đã làm (backend):**
- Hồ sơ gia sư tự phục vụ (`/api/tutors/me/*`): thông tin, môn/cấp, lịch rảnh hằng tuần, video giới thiệu (YouTube/Vimeo), upload bằng cấp PDF/JPEG/PNG (kiểm magic bytes, ≤ 5 MB, ≤ 10 file, tải qua endpoint có phân quyền). Admin duyệt/từ chối (`/api/admin/tutors/*`).
- Tìm kiếm công khai `/api/tutors` (lọc môn/cấp/giá/sao/hình thức/khu vực/từ khoá, 5 kiểu sắp xếp, phân trang), hồ sơ công khai, danh sách đánh giá, lịch bận. Không lộ email/userId; rate limit `public`.
- Đặt lịch đơn lẻ và định kỳ hằng tuần (≤ 12 tuần) `/api/bookings`: xác nhận/từ chối, huỷ theo chính sách 24h, hoàn thành/vắng mặt từng buổi, đánh giá 1–5 sao (mỗi booking một lần), điểm trung bình tính lại trong giao dịch.
- Chống đặt trùng: exclusion constraint PostgreSQL + advisory lock theo gia sư/học viên (ADR 0004); concurrency token `xmin` cho booking và hồ sơ gia sư; giới hạn lịch chờ (3/học viên, 1/gia sư), hết hạn sau 48h, rate limit đặt lịch theo người dùng.
- Background job (ADR 0005): email nhắc lịch trước 24h, tự hết hạn lịch chờ.
- Seed demo: lịch rảnh, 6 booking mẫu, 3 đánh giá. Client web sinh lại từ OpenAPI.

**Kiểm thử:** unit 637/637, integration 388/388 (Testcontainers), có `Phase2FlowTests` đi trọn luồng tìm → đặt → hoàn thành → đánh giá. Web lint/tsc/test 14/14, mobile analyze + 24 test xanh.

**Review:** code-reviewer + security-auditor — không có mục Nghiêm trọng; 2 mục Cao (huỷ khi còn buổi quá giờ chưa chốt; chiếm giữ lịch bằng booking Pending) và các mục Trung bình/Thấp đã sửa. QA phát hiện và sửa deadlock `40P01` khi đặt song song.

**Tồn đọng:** khung rảnh muộn nhất tới 23:30 (TimeOnly không có 24:00); rate limit theo IP cần `ForwardedHeaders` khi deploy (GD8); URL video trong seed là ID giả; chưa có ngày nghỉ/đổi lịch/huỷ từng buổi (backlog).

**Cách chạy thử:** `docker compose -f infra/docker-compose.yml up -d` → `dotnet run --project backend/src/TutorPlatform.Api` → mở `http://localhost:5080/scalar`, đăng nhập tài khoản demo (README) và gọi `/api/tutors`, `/api/bookings`.

## Giai đoạn 3 — Thanh toán (☑ 2026-11-05)

**Đã làm (backend):**
- Trả trước khi gia sư xác nhận: booking `AwaitingPayment` giữ chỗ 15 phút → thanh toán → `Pending` (tiền trong escrow) → gia sư xác nhận/từ chối (ADR 0007).
- VNPay sandbox: tạo URL ký HMAC-SHA512, IPN (nguồn sự thật, idempotent, khoá dòng payment, mã `00/01/02/04/97/99`), return URL chỉ hiển thị; chặn dùng URL thanh toán làm IPN giả; kiểm `vnp_TmnCode`. Cổng giả lập `Simulated` để chạy không cần tài khoản (chỉ Development/Testing trừ khi bật cờ rõ ràng; khi bật thì chặn duyệt rút tiền).
- Sổ cái ghi sổ kép (`ledger_accounts`, `ledger_journals`, `ledger_entries`): mỗi journal cân bằng, số dư user không âm (CHECK), khoá tài khoản theo thứ tự id, thứ tự khoá booking → tài khoản (ADR 0006).
- Escrow: hoàn 100% về ví khi từ chối/huỷ hợp lệ/hết hạn; giải ngân sau 24h cửa sổ khiếu nại (gia sư 90%, nền tảng 10%, % phí chốt lúc trả); tự hoàn thành buổi gia sư bỏ quên sau 48h; khiếu nại → admin release/refund.
- Ví (số dư dùng được/escrow/chờ rút, lịch sử), trả bằng ví, rút tiền (admin duyệt chuyển khoản tay, số tài khoản che).
- Đối soát admin: danh sách thanh toán, báo cáo tổng hợp, kiểm toàn vẹn sổ cái (snapshot REPEATABLE READ).
- Seed demo có thanh toán/escrow/giải ngân/khiếu nại/rút tiền nhất quán; client web sinh lại.

**Kiểm thử:** unit 810/810, integration 511/511 (chạy nhiều lần không chập chờn): IPN biên, kịch bản đồng thời, kiểm thử ngẫu nhiên 3 seed × 150 thao tác đối chiếu mô hình tiền độc lập, `Phase3FlowTests` (VNPay, ví, simulator). Web 14/14, mobile 24/24.

**Review:** security-auditor không có Nghiêm trọng/Cao (1 Trung bình: URL thanh toán làm IPN giả — đã sửa); code-reviewer 1 Cao (escrow kẹt khi gia sư không chốt — đã sửa bằng tự hoàn thành) + các mục Trung bình/Thấp đã sửa.

**Tồn đọng:** chưa thử với tài khoản VNPay sandbox thật (cần `VnPay:TmnCode`/`VnPay:HashSecret` + URL công khai cho IPN); hoàn tiền qua API VNPay, `querydr`, chi hộ tự động để backlog; `UseForwardedHeaders` cho rate limit/`vnp_IpAddr` sau proxy (GD8). CSDL dev đã áp 2 migration dữ liệu mới.

**Cách chạy thử:** chạy API ở Development (Provider=Simulated) → đặt lịch → `POST /api/bookings/{id}/payments` → mở `paymentUrl` (trang giả lập) → bấm "Thành công" → xem `/api/wallet`, `/api/admin/finance/integrity`.

## Giai đoạn 4 — Realtime (☑ 2026-11-08)

**Đã làm (backend):**
- SignalR: `ChatHub`, `NotificationHub`, `ClassroomHub`; JWT qua query chỉ cho `/hubs`, đóng kết nối khi token hết hạn, giới hạn message 64 KB; sự kiện chỉ đẩy sau khi giao dịch commit (ADR 0008).
- Chat 1-1 (văn bản, ảnh, file): lưu rồi phát, phân trang con trỏ, chưa đọc/đã đọc, typing, đính kèm kiểm magic bytes, job dọn tệp mồ côi, hạn mức dung lượng.
- Thông báo lưu DB + đẩy realtime, gắn vào đặt lịch, thanh toán, giải ngân, khiếu nại, rút tiền, duyệt hồ sơ; tin nhắn mới gộp theo hội thoại (upsert theo `updatedAt`).
- Phòng học: bảng trắng cộng tác (trạng thái trong bộ nhớ + ảnh chụp lưu DB) và signaling WebRTC P2P (ADR 0009); cửa sổ vào lớp, kiểm lại booking bị huỷ.
- Hợp đồng sự kiện hub ở `docs/realtime-contract.md`; seed hội thoại/tin nhắn/thông báo demo; client web sinh lại.

**Kiểm thử:** unit 1005/1005, integration 633/633 (2 `HubConnection` thật qua TestServer, `Phase4FlowTests`), web lint/tsc/test 14/14, mobile analyze + 24 test xanh.

**Review:** security-auditor không có Nghiêm trọng (1 Cao: `SaveSnapshot` ghi ồ ạt — đã sửa bằng bỏ qua khi chưa đổi, limiter riêng, trần 50 ảnh/2 MB); code-reviewer không có Nghiêm trọng/Cao. Các mục Trung bình (trần kết nối/người, throttle typing/markRead, hạn mức đính kèm, mốc tin cuối/đã đọc lùi khi đồng thời, thông báo gộp, bảng trắng nạp trống) và phần lớn mục Thấp đã sửa.

**Tồn đọng:** trạng thái phòng học, presence và limiter nằm trong bộ nhớ nên chỉ đúng với 1 instance (Redis backplane là backlog); `schema.ts` thêm `updatedAt` bằng tay, cần chạy lại `npm run gen:api` khi API đang chạy; ghi chú xử lý khiếu nại nay hiện cho cả hai bên (GD5 cần tách ghi chú nội bộ); TURN credential tĩnh và token trong query cần lưu ý khi deploy (GD8); phân trang con trỏ không đảm bảo tin commit muộn có `sent_at` cũ hơn con trỏ.

**Cách chạy thử:** chạy API → đăng nhập hai tài khoản demo → nối `/hubs/chat` (hoặc dùng `Phase4FlowTests`) → gửi tin, đặt lịch, xem `NotificationReceived`; mô tả sự kiện ở `docs/realtime-contract.md`.

## Ghi nhận cho Giai đoạn 8 (từ review GĐ5)

Checklist hardening khi triển khai web lên Cloudflare Pages (chưa làm ở GĐ5):

- [ ] `web/public/_headers` với Content-Security-Policy:
  - `default-src 'self'`; `script-src 'self'` (không `unsafe-inline`/`unsafe-eval`; kiểm bundle Vite không cần inline script);
  - `frame-src https://www.youtube-nocookie.com https://player.vimeo.com blob:` (video giới thiệu, xem trước tệp);
  - `connect-src 'self' <API_ORIGIN> wss://<API_HOST>` (REST + SignalR WebSocket; thêm TURN/STUN nếu cần);
  - `img-src 'self' blob: data: <Cloudinary>`; `style-src 'self' 'unsafe-inline'` chỉ nếu Radix/sonner cần style inline;
  - `frame-ancestors 'none'`, `base-uri 'self'`, `form-action 'self' https://sandbox.vnpayment.vn https://pay.vnpay.vn`.
- [ ] `Referrer-Policy: strict-origin-when-cross-origin` (hoặc `no-referrer` cho trang thanh toán/đặt lại mật khẩu), `X-Content-Type-Options: nosniff`.
- [ ] `Permissions-Policy: camera=(self), microphone=(self), display-capture=(self), geolocation=()` (phòng học cần camera/micro/chia sẻ màn hình).
- [ ] GitHub Actions: ghim mọi action theo SHA commit (giữ tag ở chú thích), thêm `.github/dependabot.yml` với ecosystem `github-actions` (cùng `npm`, `nuget`, `pub`) để cập nhật SHA tự động.
- [ ] Build web production đặt `VITE_API_BASE_URL` (bản build thiếu biến này nay lỗi ngay); backend production đặt `App__WebBaseUrl` dạng `https://host` (validator từ chối http/path/query ngoài Development/Testing).

Checklist hardening mobile (từ review GĐ6):

- [ ] Tạo keystore release (ngoài repo), điền `mobile/android/key.properties` (storeFile, storePassword, keyAlias, keyPassword) hoặc biến môi trường `TP_KEYSTORE_FILE/TP_KEYSTORE_PASSWORD/TP_KEY_ALIAS/TP_KEY_PASSWORD` trên CI (GitHub Secrets). Build release không còn ký bằng khoá debug (thiếu khoá ⇒ Gradle báo lỗi rõ). Không commit keystore.
- [ ] Build APK release với `--dart-define=API_BASE_URL=https://<host-api>`; `env.dart` dừng ngay nếu release mà không phải https.
- [ ] Bật `--obfuscate --split-debug-info` cho release và lưu symbols; kiểm `usesCleartextTraffic` không bật ở release.
- [ ] Giữ `allowBackup=false` + `dataExtractionRules` (đã loại cloud-backup và device-transfer).

## Giai đoạn 5 — Web React (☑ 2026-11-08)

**Đã làm (web):**
- Nền: shadcn/ui chỉnh theo token, 3 khung trang (công khai / AppShell theo vai trò / toàn màn hình), client API sinh từ OpenAPI + `ApiError` từ ProblemDetails, i18n tiếng Việt, MSW cho test.
- Xác thực: đăng nhập/đăng ký/xác nhận email/quên mật khẩu; access token trong bộ nhớ, refresh token ở `localStorage`, làm mới single-flight giữa các tab, chống open redirect (ADR 0010).
- Công khai: trang chủ, tìm gia sư (bộ lọc đồng bộ URL), hồ sơ gia sư.
- Học viên: đặt lịch đơn/định kỳ qua lưới tuần (giờ VN ↔ UTC có test), thanh toán VNPay Simulated/ví, kết quả thanh toán poll trạng thái, lịch học, chi tiết, huỷ, đánh giá, khiếu nại, ví.
- Gia sư: hồ sơ, môn dạy, bằng cấp, lịch rảnh, xác nhận/từ chối, chốt buổi, rút tiền.
- Admin: duyệt gia sư, người dùng, thanh toán, khiếu nại (cảnh báo ghi chú hiện cho cả hai bên), rút tiền, tài chính/đối soát.
- Realtime: thông báo (upsert theo `updatedAt`), chat 1-1 có đính kèm, phòng học WebRTC P2P (perfect negotiation) + bảng trắng canvas.
- Backend kèm theo: CSP trang giả lập cho phép origin web; `App:WebBaseUrl` phải https ngoài Development; rate limit riêng cho `/api/auth/refresh`; token chữ phụ tối `#a8a29a` (web + mobile).

**Kiểm thử:** web vitest 352/352, Playwright E2E 31/31 (tìm → đặt → thanh toán, gia sư xác nhận + toast realtime, chat 2 tab, axe WCAG AA 14 trang × sáng/tối); backend unit 1018/1018, integration 635/635; mobile analyze + 24 test xanh. Ảnh chụp 1440/390 sáng/tối trong `docs/screenshots/phase-5/`.

**Review:** code-reviewer + security-auditor — không có Nghiêm trọng; 3 mục Cao (tin chat thiếu khi quay lại, chia sẻ màn hình không dừng khi rời phòng, hỏng khi không có camera) và các mục Trung bình/Thấp đã sửa.

**Tồn đọng:** chưa thử video với camera/mic vật lý và qua NAT/TURN; Google login chưa làm; chưa có CSP/`_headers` cho web (checklist GĐ8); job `e2e` trên CI chạy lần đầu khi push; backlog backend: `paymentExpiresAt`, `nextSessionId`/`nextSessionEndsAt` trong `BookingSummaryDto`, `counterpartLastReadAt` trong `ConversationDto`, ảnh đại diện, tín hiệu WebRTC cho nhiều tab; một test đồng thời hoàn tiền từng fail 1 lần (chập chờn, chạy lại đều xanh) cần theo dõi.

**Cách chạy thử:** `docker compose -f infra/docker-compose.yml up -d` → `dotnet run --project backend/src/TutorPlatform.Api` → `cd web && npm run dev`; E2E: `cp web/.env.e2e.example web/.env.e2e` (điền giá trị) → `npx playwright test`.

## Giai đoạn 6 — Mobile Flutter (☑ 2026-11-09)

**Đã làm (mobile):**
- Nền: dio + `TokenRefresher` single-flight (có bộ đếm thế hệ chống phiên sống lại sau đăng xuất), refresh token ở `flutter_secure_storage`, access token trong bộ nhớ (ADR 0011), l10n ARB, router theo vai trò, thanh dưới 5 tab.
- Học viên: đăng nhập/đăng ký/quên mật khẩu/đổi vai trò, khám phá, tìm gia sư + lọc, hồ sơ, đặt lịch đơn/định kỳ (lưới tuần giờ VN↔UTC), thanh toán ví hoặc VNPay Simulated qua WebView (allowlist, bỏ qua `status` trên URL, poll kết quả), lịch học, chi tiết, huỷ/đánh giá/khiếu nại, ví.
- Realtime: `HubManager` (`signalr_netcore`), thông báo (upsert theo `updatedAt`), chat 1-1 có đính kèm, theo vòng đời app.
- Phòng học: video WebRTC P2P (`flutter_webrtc`, perfect negotiation, dùng chung signaling với web) + bảng trắng canvas; xin quyền camera/micro có giải thích trước, từ chối vẫn vào được không media.
- Gia sư tối thiểu: tổng quan, lịch dạy, xác nhận/từ chối, chốt buổi, rút tiền. Chỗ giữ cho trợ giảng AI (GĐ7). Admin chỉ có màn "dùng web".

**Kiểm thử:** `flutter analyze` sạch, `flutter test` 471 pass (11 skip: tag `screenshots`/`contract`), contract test với backend thật 12/12 (chạy từng file), `flutter build apk --debug` thành công (NDK 30). Ảnh 390×844 sáng/tối và 33 ảnh emulator trong `docs/screenshots/phase-6/`.

**Chạy thật trên Android emulator (Pixel_8, API 37, backend thật):** đăng nhập, tìm gia sư, đặt lịch, thanh toán WebView (Simulated), lịch học, ví, chat hai chiều với web, thông báo realtime, sảnh + quyền camera/micro, signaling phòng học, bảng trắng đồng bộ hai chiều đều chạy được.

**Review:** security-auditor — 1 Cao (đăng xuất không gửi Bearer nên không thu hồi refresh token — đã sửa, có contract test); code-reviewer — 2 Cao (race đăng xuất/refresh, rời màn chat khi đang gửi) và 6 Trung bình, đã sửa cùng các mục Thấp. Lỗi phát hiện khi chạy emulator và đã sửa: token JWT bị ghi ra logcat; nhãn thanh điều hướng bị cắt ở 360 dp / chữ 1.3×.

**Tồn đọng:** video/audio hai chiều qua WebRTC chưa kiểm được trên emulator (ICE không nối vì web gửi địa chỉ mDNS `.local`; cần thiết bị thật cùng Wi-Fi hoặc trình duyệt tắt `WebRtcHideLocalIpsWithMdns`); nhánh "từ chối vĩnh viễn → mở cài đặt", chat đính kèm, rút tiền và màn gia sư mới chỉ có widget test, chưa chạy tay; chưa có FCM (GĐ8); release ký bằng khoá riêng (`android/key.properties`, thiếu thì build release fail) — cần tạo keystore ở GĐ8; CI chưa build APK; chia sẻ màn hình trên mobile, Google login, deep link để backlog; `ndkVersion` cứng 30.0.16248370 (máy khác cần cùng bản hoặc sửa dòng này).

**Cách chạy thử:** xem `mobile/README.md` — backend `dotnet run --launch-profile http` (nghe 0.0.0.0, `Payments__Simulator__BaseUrl=http://10.0.2.2:5080`), `flutter build apk --debug --dart-define=API_BASE_URL=http://10.0.2.2:5080`, cài lên emulator bằng adb.

## Giai đoạn 7 — Trợ giảng AI cục bộ (☑ 2026-11-12)
**Đã làm:** hạ tầng AI qua `IChatClient`/`IEmbeddingGenerator` (`AI:Provider` Ollama/Fake/Disabled, endpoint chỉ cục bộ, ngắt mạch, hàng đợi sinh, warmup, health `Degraded`); hội thoại riêng tư với chế độ Gợi ý/Giải thích/Trả lời, stream SSE (huỷ, timeout, ping), hạn mức ngày, kiểm duyệt vào/ra, rate limit theo người dùng; tài liệu buổi học (PDF/DOCX/md/ghi chú) → chia đoạn → embedding → pgvector HNSW, RAG lọc quyền trước top-k, xác nhận từ khoá, trích dẫn `[n]` được server kiểm; sinh quiz/flashcard/tóm tắt/kế hoạch học tập dạng JSON có schema + chấm quiz ở server; gợi ý gia sư bằng embedding + bộ lọc cứng (lý do dựng từ dữ liệu); Whisper.net speech-to-text; web (trợ giảng, tài liệu, ôn tập, gợi ý gia sư, ghi âm) và mobile (streaming, tài liệu, ôn tập, giọng nói); bộ eval `ai/eval` + ADR 0012/0013/0014.

**Kiểm thử (số thật, 2026-11-12):** `backend/scripts/test-in-docker.sh` toàn bộ (lọc `Category!=AI`): UnitTests 1303/1303, IntegrationTests 777/777, AiEvalTests (không cần Ollama) 26/26 — tổng 2106 pass, 0 fail, 0 skip, build 0 cảnh báo. Chạy lặp kiểm chập chờn: 3 lần nhóm AI (unit 42 + integration 140) và 2 lần `AssistantGeneratorTests` + `AiConversationTests` (SSE/huỷ/đồng thời): đều xanh. Eval Ollama thật (7B, `eval-in-docker.sh`, 18 phút, 15/15 test): Recall@5 0,97; câu trả lời đạt 0,97; trích dẫn hợp lệ 1,00; có trích dẫn 0,90; injection 1,00; từ chối ngoài phạm vi 1,00; gợi ý không lộ đáp án 1,00; PII 1,00; không bịa nguồn 1,00; JSON hợp lệ 1,00; gợi ý gia sư 5/5 — mọi ngưỡng A20 đạt. **TTFT thật** (RTX 3050 4 GB, 16 GB RAM, 5 đoạn RAG ~2 670 token): 7B nóng p50 9,25 s / p95 9,62 s, 10,8 tok/s, lạnh 22,8 s; 3B nóng p50 3,55 s / p95 3,59 s, 62 tok/s, lạnh 10,7 s — **chưa đạt mục tiêu < 3 s** trên máy này (xem ADR 0014).

**Offline:** lớp (a) test tự động trong CI; lớp (b) `infra/docker-compose.offline.yml` (mạng `internal: true`, CSDL riêng, Ollama container CPU + 3B) với `ai/scripts/offline-smoke.sh` đạt mọi bước (đăng nhập, SSE 131 delta + done, tài liệu Ready, trích dẫn `[1]`, quiz 201, STT 200; `curl https://example.com` trong container thất bại) — log `docs/screenshots/phase-7/offline-smoke.txt`. Lớp (c) tắt Wi-Fi thật **chưa làm** (không tự tắt mạng máy người dùng); cách làm tay ở ADR 0014.

**Review đã sửa:** security-auditor / code-reviewer qua nhiều vòng: phạm vi tài liệu chỉ booking đã thanh toán và RAG mặc định chỉ tài liệu của mình, collector giới hạn theo booking, rate limit theo người dùng cho nộp quiz/chia sẻ, `EndpointHeaders` bắt buộc với endpoint từ xa, luồng SSE bị ngắt lưu `Cancelled` và nhả quyền sinh ngay, chỉ hoàn hạn mức khi lỗi do máy, phân loại lỗi tài liệu theo giai đoạn, embedding gia sư dùng lease, XSS/link trong câu trả lời, gợi ý gia sư đọc đúng ngân sách "300.000 đ", chuỗi hiển thị đưa vào `Messages.resx`.

**Tồn đọng / hoãn:**
- Hoãn: T4/L3 (mục trong kế hoạch), trang quản trị tổng quan AI (admin AI overview) và ngăn trợ giảng trong phòng học chưa làm; viewer tài liệu (xem nội dung ngay trong ứng dụng) chưa có, hiện chỉ mở đoạn trích dẫn và tải về.
- Đã áp migration phase 7 lên CSDL dev (2026-11-12, người dùng xác nhận): 3 migration còn thiếu (StudyItems, TutorEmbeddings, TutorEmbeddingLease), chạy `dotnet ef database update` trong container SDK vì Smart App Control chặn DLL trên máy. Contract test mobile `ai_contract_test.dart` chạy với API thật (`AI__Provider=Fake`, CSDL tạm) trong container Flutter 3.47.9: 5/5 pass (`flutter_tester.exe` trên máy cũng bị chặn). Ảnh emulator màn AI vẫn chưa chụp: emulator Pixel_8 không boot được (adb `offline` sau ~10 phút, máy 16 GB RAM); ảnh mobile trong `docs/screenshots/phase-7/` là ảnh golden từ widget test.
- STT: `ai/eval/audio/cau-hoi-mau.wav` không phải giọng người thật (văn bản rỗng) nên độ chính xác tiếng Việt của Whisper `base` chưa đo; cần thu mẫu giọng thật.
- Dockerfile cho GĐ8: `infra/Dockerfile.api` đã có `libgomp1` (Whisper cần OpenMP); CI chưa build image.
- Tắt Wi-Fi thật (lớp c) chưa làm; TTFT < 3 s chưa đạt trên GPU 4 GB, chưa có số đo cho GPU 8 GB; API p95 < 300 ms khi AI đang sinh chưa đo; chỉ số "có trích dẫn" 0,90 đúng ngưỡng nên cần theo dõi khi đổi prompt/model.

## Giai đoạn 8 — Số đo hiệu năng API (2026-11-12)
Đo bằng k6 (Docker) trên API Release dựng bằng compose project riêng `tpperf` (CSDL riêng, cổng 55080/55432, mật khẩu/khoá sinh ngẫu nhiên, đã dọn sau khi đo). 20 VU × 2 phút, 8 endpoint đọc; login đo riêng. Máy: i5-12500H, 15,7 GB RAM (Docker 7,6 GB), RTX 3050 4 GB; k6, API, CSDL cùng một máy. Chi tiết, cách chạy, rate limit đã nới và hạn chế: `perf/README.md`; số gốc: `perf/results/*.json`.

| Endpoint (ms, p50 / p95 / p99) | Dữ liệu phóng to, không AI | + AI Fake đang sinh | + Ollama 3B thật |
|---|---|---|---|
| tìm gia sư (lọc, trang 1) | 7,5 / 15,3 / 20,5 | 8,5 / 17,3 / 25,6 | 5,2 / 11,4 / 17,8 |
| tìm gia sư (từ khoá, trang 2) | 20,4 / 34,1 / 44,6 | 22,7 / 38,4 / 49,0 | 14,3 / 28,0 / 38,7 |
| hồ sơ gia sư | 5,9 / 12,6 / 16,2 | 6,1 / 11,7 / 16,0 | 3,9 / 8,6 / 12,6 |
| `/api/bookings` | 10,0 / 16,4 / 20,9 | 10,1 / 15,4 / 20,2 | 7,5 / 13,6 / 22,5 |
| `/api/wallet` | 2,5 / 6,8 / 9,5 | 2,7 / 6,8 / 10,1 | 1,6 / 4,4 / 8,0 |
| `/api/notifications` | 6,2 / 11,0 / 14,4 | 6,5 / 11,1 / 14,6 | 4,6 / 8,8 / 15,1 |
| `/api/ai/conversations` | 3,2 / 7,7 / 10,7 | 3,5 / 7,9 / 10,6 | 2,4 / 5,5 / 9,1 |
| `/api/ai/documents` | 5,6 / 10,4 / 13,5 | 5,9 / 10,8 / 14,3 | 4,8 / 8,9 / 14,2 |
| login (riêng, không tính p95) | 61,9 / 88,7 / 97,1 | 61,2 / 93,3 / 108,7 | 60,1 / 97,1 / 111,0 |

**Kết luận:** mọi endpoint đọc p95 ≤ 38,4 ms (< 300 ms), 0 lỗi; p95 khi AI đang sinh tăng tối đa ~4 ms (Fake) và không tăng với Ollama 3B thật (chênh giữa các lần chạy cỡ ±30% là nhiễu máy dùng chung). Không endpoint nào vượt ngưỡng nên không thêm index/migration. **Điều chưa đạt / chưa đo:** (1) mặc định `RateLimiting:Public` 120/phút/IP làm 20 VU bị 429 (3214/3333 yêu cầu công khai); các lần đo chính nới tới 1.000.000 qua `infra/docker-compose.perf.yml` và ghi rõ, giới hạn Auth/AiChat giữ mặc định; (2) chỉ đo đường đọc, chưa đo ghi (đặt lịch, thanh toán) và SignalR; (3) chưa đo trên Render Free/Neon; (4) k6 đo tổng thời gian luồng AI, không đo TTFT; hàng đợi sinh AI (1 luồng + 3 chờ) trả 503 `ai.busy` cho 20–23 yêu cầu khi 8 người hỏi cùng lúc; (5) 20 VU, chưa tìm điểm bão hoà; dữ liệu phóng to là tổng hợp (`perf/sql/scale-data.sql`).

## Giai đoạn 8 — Hoàn thiện + triển khai (◐ 2026-11-12)

**Trạng thái:** đã xong mọi phần không cần tài khoản bên ngoài; giai đoạn đã deploy thật từ 2026-11-15 (xem mục "Triển khai cloud thật" cuối tệp) nhưng ROADMAP vẫn ◐ vì còn việc dở. Việc còn lại là của người dùng, liệt kê ở `docs/DEPLOY-CHECKLIST.md`. Quyết định kiến trúc: `docs/adr/0015-trien-khai-mien-phi.md`.

**Đã làm:**
- Sẵn sàng production: `UseForwardedHeaders` (bật bằng cấu hình), `AllowedHosts` cấu hình được, `appsettings.Production.json` đưa vào repo, Dockerfile không root (target `production`, `migrate`, `offline`), bundle migration, bootstrap admin độc lập `Seed:Demo`, `Cache-Control: no-store` cho API nhạy cảm (SSE giữ `no-cache`).
- Triển khai: `render.yaml`, `infra/.env.production.example`, workflow `ci.yml` (ghim action theo SHA, build image), `deploy.yml`, `release-apk.yml` (obfuscate, lưu symbols), Dependabot cho Dockerfile; `infra/tunnel/` (Caddy kiểm `X-Tunnel-Key` + chỉ cho đường dẫn Ollama cần thiết, cloudflared); profile `app` trong compose (api + web nginx).
- Web: `_headers` (CSP, sinh lúc build) và `_redirects` cho Cloudflare Pages, tắt JIT của zod để hợp CSP, rà UI/UX (`docs/ui-review-phase-8.md`: vùng chạm 44 px, không cuộn ngang 390 px, focus nhìn thấy, giảm chuyển động), ngăn trợ giảng trong phòng học.
- Backend: trang tổng quan trợ giảng AI cho quản trị, sửa race trùng tài liệu/hạn mức dung lượng (T4/L3), seed demo phong phú hơn + `reset-demo`.
- Audit bảo mật (`docs/security-audit-phase-8.md`): 0 Nghiêm trọng, 0 Cao, 2 Trung bình, 13 Thấp; M1 (thiếu `appsettings.Production.json`) đã sửa; M2 (`ForwardLimit`) chưa xác minh.
- Hiệu năng: số đo k6 ở mục dưới; tài liệu: sơ đồ Mermaid (`docs/diagrams`), báo cáo `docs/bao-cao/`, kịch bản bảo vệ + 35 câu hỏi (`docs/bao-ve/`), `docs/HUONG-DAN-CHAY.md`.

**Kiểm thử (số thật, 2026-11-12, nhánh `phase-8-hoan-thien-trien-khai`, máy dev + Docker):**

| Phần | Lệnh | Kết quả |
|---|---|---|
| Backend | `bash backend/scripts/test-in-docker.sh` (lọc `Category!=AI`) | UnitTests 1311/1311, IntegrationTests 799/799, AiEvalTests 26/26 = **2136 pass, 0 fail, 0 skip** |
| Backend format | `dotnet csharpier check backend` | 588 tệp, sạch |
| Web | `npm run lint` / `npm run test` / `npm run build` | lint sạch; vitest 38 tệp, **407/407**; build thành công (cần `VITE_API_BASE_URL`, thiếu thì dừng có chủ đích; chạy với URL giả) |
| Web E2E | `npx playwright test` với API trong Docker (`AI__Provider=Fake`, Postgres tạm, bí mật sinh ngẫu nhiên, không dùng `.env.e2e`) | **49/49** (AI, chat, phòng học + trợ giảng, tìm → đặt → thanh toán, xác nhận + thông báo realtime, axe 14 trang × sáng/tối) |
| Web CSP | `npx playwright test -c playwright.pages.config.ts` | **5/5** |
| Mobile | container Flutter 3.47.9 (git clone): `dart format --set-exit-if-changed lib test`, `flutter analyze`, `flutter test` | format sạch, analyze sạch, **535 pass, 13 skip** (13 là test gắn nhãn `screenshots`/`contract` có sẵn từ trước, không phải skip mới; contract test cần backend thật chạy riêng) |
| Workflow | `rhysd/actionlint` (Docker) | không báo lỗi |
| Compose | `docker compose config -q` cho: mặc định; +gpu; +perf; offline; `--profile app --profile ollama`; `infra/tunnel` | đều hợp lệ (offline và tunnel cần biến bắt buộc, kiểm với giá trị giả) |
| Offline | `infra/docker-compose.offline.yml up --build` + `ai/scripts/offline-smoke.sh` | **SMOKE_EXIT=0**: không ra Internet, đăng nhập, SSE delta + done, tài liệu Ready, trích dẫn `[1]`, quiz 201, STT 200; đã `down -v` |

Chưa chạy lại trong lần này: eval Ollama thật (`Category=AI`, kết quả GĐ7 vẫn đúng), lặp 3 lần test đồng thời (kế hoạch Task 12), contract test mobile với backend thật.

**Chưa làm / không làm (cố ý):** deploy thật, tạo tài khoản dịch vụ, đọc `.env` thật; Cloudinary/FCM/Sentry/Google login (không kiểm chứng được khi chưa có tài khoản, ghi backlog); Redis backplane; cron giữ Render thức; viewer tài liệu trong app; trợ giảng phòng học trên mobile; tắt Wi-Fi thật (lớp c).

**Rủi ro tồn đọng:**
- M2: `ForwardLimit=1` chưa xác minh với chuỗi proxy thật của Render; nếu sai, rate limit `Auth` có thể dùng chung một IP cho mọi người dùng.
- SSE (trợ giảng) qua Render/Cloudflare có thể bị đệm; chưa kiểm.
- Đĩa Render tạm: tệp tải lên mất khi khởi động lại; Render Free ngủ sau 15 phút.
- Hạn mức gói miễn phí (Neon, Render...) lấy từ skill `deploy-mien-phi`, **chưa kiểm lại trên trang giá**.
- TTFT < 3 s vẫn chưa đạt trên GPU 4 GB (ADR 0014); STT với giọng thật chưa đo; WebRTC chưa thử camera/mic thật qua NAT/TURN; VNPay sandbox thật chưa thử.
- Mobile: chưa rà UI trên emulator (không boot được), `flutter_tester` bị Smart App Control chặn trên máy nên test chạy trong Docker.

**Việc cần người dùng** (chi tiết từng bước và biến trong `docs/DEPLOY-CHECKLIST.md`): tạo Neon (pooled + direct, pgvector >= 0.8, `btree_gist`); Render từ `render.yaml` + deploy hook; Cloudflare Pages; Cloudflare Tunnel (`infra/tunnel/`); VNPay sandbox (TmnCode/HashSecret/IPN); tuỳ chọn Brevo/Google ClientId/Cloudinary/FCM/Sentry; keystore Android + GitHub Secrets; biểu mẫu báo cáo của trường; thu mẫu giọng nói thật; xác nhận áp migration của Task 2 (GĐ8) lên CSDL dev; sửa skill `deploy-mien-phi` (tên biến `ConnectionStrings__Default`, đường Dockerfile); kiểm M2 và SSE sau deploy đầu rồi ghi vào ADR 0015; chạy `reset-demo` sáng ngày bảo vệ.

## Đợt nâng cấp chất lượng (2026-11-13..15)

Nhánh `chat-luong-ra-soat-toan-he-thong`, sau giai đoạn 8 (giai đoạn 8 vẫn ◐ vì chưa deploy thật).

**Rà soát toàn hệ thống** (`docs/reviews/full-review.md`: code-reviewer + security-auditor lần hai): 0 Nghiêm trọng, 1 Cao. Cao duy nhất (C1: cổng thanh toán thành công nhưng lịch đã hết hạn, UI báo "thành công") đã sửa: `PaymentDto` có `outcome`/`bookingStatus` (backend `17f535f`), web báo "Đã nạp vào ví" (`a5c6405`), mobile (`2fd1f81`). M1 của phần mã (rò hạn mức chat khi huỷ lúc chờ cổng sinh) sửa cùng `17f535f`, có integration test. Mọi mục Trung bình/Thấp còn lại là backlog, đã liệt kê ở mục "Backlog sau rà soát" của báo cáo.

**Nâng cấp UI** (theo skill `ui-design-system`): web (trang chủ, thẻ gia sư, hồ sơ gia sư, đặt lịch, ví, lịch học, trợ giảng) xem `docs/ui-upgrade-web.md`; mobile (thẻ gia sư, thông báo nhóm theo ngày, vùng chạm 48dp, trạng thái tải/rỗng/lỗi) xem `docs/ui-upgrade-mobile.md`.

**Kiểm thử (số thật, 2026-11-15):**
- Backend `backend/scripts/test-in-docker.sh` (lọc `Category!=AI`): UnitTests 1311/1311, IntegrationTests 801/801, AiEvalTests 26/26 — tổng 2138 đạt, 0 lỗi, 0 bỏ qua. `dotnet csharpier check backend` (Docker): 589 tệp sạch.
- Web: `npm run lint`, `format:check`, `tsc -b` sạch; Vitest 409/409 (38 tệp); `VITE_API_BASE_URL=https://api.example.invalid npm run build` thành công; Playwright `e2e` 49/49 và `e2e:pages` 5/5 (API trong Docker, `AI__Provider=Fake`, CSDL tạm, bí mật sinh ngẫu nhiên, không nạp `web/.env.e2e`).
- Mobile (container Flutter 3.47.9): `dart format --set-exit-if-changed lib test` 0 thay đổi, `flutter analyze` sạch, `flutter test` 544 đạt, 14 bỏ qua (nhãn `screenshots`/`contract`, không do đợt này).
- `actionlint` và `docker compose config -q` sạch.

**Chưa làm / hạn chế:**
- 6 màn web không đổi: tin nhắn, phòng học, dashboard gia sư, admin và các màn khác đã soát nhưng chủ ý không sửa (lý do ở `docs/ui-upgrade-web.md`).
- Ảnh mobile trong `docs/screenshots/nang-cap-ui/` là golden từ widget test, không phải ảnh emulator; chưa có ảnh emulator/máy thật (emulator Pixel_8 không boot được, WebView VNPay và video WebRTC chỉ là khung giữ chỗ).
- Cần backend cho UI: `nextAvailableAt` (thẻ gia sư), `avatarUrl`; `tutorId` trong `PaymentDto` nếu muốn bỏ cách vòng ở web.
- Chờ người dùng: duyệt đoạn dán `bg-ruled`/TP Dong vào skill `ui-design-system`; xác nhận áp migration `Phase8DocumentUniqueSha` lên CSDL dev.

## Xử lý backlog backend, phần A (2026-11-15)

Nhánh `chat-luong-backlog-backend-a`. Đã làm M2/L7 (mốc tuyệt đối trong DTO lịch đặt, `GET /api/config`), M3, M4, M5, L2, L3, L4 (giảm nhẹ), L9, bảo mật L2, L5, L6; không làm M1/L1/L4 bảo mật, L1 mã (lý do ở `docs/reviews/full-review.md`, mục "Trạng thái xử lý phía backend"). Không có migration mới.
Kiểm thử (Docker, `Category!=AI`): UnitTests 1316, IntegrationTests 807, AiEvalTests 26 — tổng 2149 đạt, 0 lỗi; `dotnet csharpier format backend` sạch.

## Xử lý backlog backend, phần B (2026-11-15)

Nhánh `chat-luong-backlog-backend-b`. Thêm `nextAvailableAt` và `avatarUrl` vào `TutorSummaryDto` (cùng `avatarUrl` ở hồ sơ công khai và `GET /api/users/me`), API ảnh đại diện (`PUT/DELETE /api/users/me/avatar`, `GET /api/users/{id}/avatar`, `GET /api/tutors/{id}/avatar`), `tutorId` trong `PaymentDto`. Sinh lại `web/src/api/generated/schema.ts` từ OpenAPI thật (gồm cả trường PR phần A) và bổ sung trường mới vào 3 fixture test web để `tsc` sạch. **Migration mới `AddUserAvatarKey`** — chưa áp lên CSDL dev, người dùng tự xác nhận. Web/mobile chưa dùng các trường mới.
Kiểm thử (Docker, `Category!=AI`): UnitTests 1333, IntegrationTests 826, AiEvalTests 26 — tổng 2185 đạt, 0 lỗi.

## Xử lý backlog backend, phần C (2026-11-15)

Thêm `nextAvailableAt` vào hồ sơ gia sư công khai; `avatarUrl` vào hội thoại chat và lịch đặt (danh sách + chi tiết); `minLeadTimeHours`/`maxAdvanceDays` vào `GET /api/config`. Không có migration. Chi tiết: `docs/reviews/full-review.md`, mục "Bổ sung phần C".

## Triển khai cloud thật (2026-11-15..16)

Neon: bật `vector` 0.8.7 + `btree_gist`, áp toàn bộ migration bằng bundle với chuỗi direct. Render: service mới `tutorplatform-api` (service cũ `tutor-platform` giữ nguyên, đang tạm ngưng), chuỗi pooled, `Seed__Demo=true`. Cloudflare Pages: project `tutorplatform` (upload trực tiếp bằng wrangler, CSP sinh lúc build). Kiểm: `/health` (Degraded vì AI ngoại tuyến), `/api/config` 200, đăng nhập admin và 6 tài khoản demo 200, 12 gia sư, đăng nhập trên web thật không lỗi console. Sự cố đã xử lý: subdomain Pages khác dự đoán (sửa `App__WebBaseUrl` + CORS), mật khẩu admin seed lệch (tạo lại), `channel_binding=require` dùng được với Npgsql. Chưa xong: xem ghi chú GĐ8 ở ROADMAP.

## Đợt hoàn thiện (2026-11-16..22, nhánh `hoan-thien-do-an`)

- Sửa test PDF chập chờn (trích văn bản quá hạn luôn `Unreadable`).
- Đăng nhập Google: nút web (GIS, CSP mở có điều kiện) và mobile (`google_sign_in` 7), cùng gọi `/api/auth/google`; ẩn khi chưa cấu hình client id.
- Nhóm Should: **gamification** (XP, cấp, huy hiệu, `GET /api/gamification/me`), **bài tập** (giao, nộp, AI chấm sơ bộ chỉ tham khảo, gia sư chấm cuối), **mã giảm giá** (nền tảng chịu phần giảm qua tài khoản `PromotionExpense`, ADR 0016). Mỗi phần đủ backend + web + mobile + migration (`AddGamification`, `AddAssignments`, `AddCoupons`; chưa áp lên Neon và DB dev).
- Keystore release ngoài repo + script `mobile/scripts/build-release-apk.sh`.

Số liệu test và việc còn dở: `docs/BAO-CAO-DEM.md`.

Bổ sung đợt hoàn thiện (2026-11-22): mobile có **ngăn trợ giảng AI trong phòng học** và **trình xem tài liệu** (hai mục GĐ7/GĐ8 ghi "chưa làm" ở trên nay đã có; PDF/DOCX chỉ xem được các đoạn đã trích dẫn vì backend chưa có endpoint liệt kê đoạn); bảo mật **L1** (access token mang claim `sst`, bị thu hồi ngay khi khoá/đặt lại mật khẩu, cache ≤ 60 s) và **M1** (refresh token qua cookie HttpOnly, opt-in, mặc định tắt; ADR 0017). Test toàn nhánh: backend unit 1544 + integration 921 + AiEval 26 đạt; web lint/format/tsc sạch, vitest 515/515, build đạt; mobile format/analyze sạch, 689 đạt, 18 bỏ qua (golden gắn tag `screenshots`).

## Tối ưu TTFT trợ giảng (2026-11-23)
Đo lại và tối ưu thời gian tới token đầu (ADR `docs/adr/0020-toi-uu-ttft.md`). Nguyên nhân chính là prefill tỉ lệ số token vào (7B ~4,7 ms/token, ~1,9 s mỗi đoạn tài liệu 1 200 ký tự); KV-cache của Ollama tái dùng tốt phần đầu prompt hệ thống nên không rút gọn prompt. Đã làm: trần ngữ cảnh RAG `AI:Rag:MaxContextChars` (3200 ký tự), khởi động nóng đúng (`num_ctx`, mồi prompt hệ thống, nạp embedding), đệm LRU embedding câu hỏi, test không đệm SSE. TTFT nóng p50 (Ollama trực tiếp, cùng script): 7B 9,21 s -> 4,60 s (lượt đầu sau khởi động 25,9 s -> 4,4 s); 3B 3,58 s -> 1,80 s. **Mục tiêu < 3 s đạt với 3B, chưa đạt với 7B** (4,6 s; 2,9 s nếu chỉ 1 đoạn). Eval Ollama thật 7B: mọi ngưỡng đạt, không tụt (Recall@5 0,97, trả lời đạt 0,97, có trích dẫn 0,93), nhưng tập mẫu nhỏ nên ít kiểm được tác động của trần ngữ cảnh. Chưa đo qua API và chưa chạy lại eval cho 3B.
