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
