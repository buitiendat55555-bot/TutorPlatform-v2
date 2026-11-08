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
