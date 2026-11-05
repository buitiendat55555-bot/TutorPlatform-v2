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
