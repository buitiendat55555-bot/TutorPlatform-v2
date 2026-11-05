# ADR 0004 — Chống đặt trùng lịch gia sư bằng exclusion constraint của PostgreSQL

- Trạng thái: Chấp nhận
- Ngày: 2026-11-05
- Giai đoạn: 2 (Nghiệp vụ gia sư) — quyết định D1 trong `docs/plans/phase-2.md`

## Bối cảnh
Học viên đặt lịch theo khung rảnh hằng tuần của gia sư; một lịch định kỳ sinh tới 12 buổi (`booking_sessions`). Hai học viên có thể gửi yêu cầu cùng lúc cho cùng một khung giờ. Nếu chỉ kiểm tra trùng giờ bằng code ("đọc các buổi `Scheduled` chồng khoảng → không có thì chèn"), hai giao dịch READ COMMITTED đều không thấy bản ghi của nhau và cùng chèn thành công — gia sư bị đặt hai lịch một giờ. Đây là race condition kinh điển "check-then-act", không phát hiện được bằng test tuần tự.

Yêu cầu: chặn chắc chắn ở mọi đường ghi (API, seed, job nền, code viết sau này), trả lỗi rõ ràng cho client, và vẫn tuân thủ quy tắc "schema chỉ đổi bằng EF Core migration".

## Quyết định
1. `booking_sessions` lưu thêm `tutor_profile_id` (phi chuẩn hoá từ `bookings`) để ràng buộc nằm trên một bảng.
2. Migration `Phase2TutorBusiness` bật extension `btree_gist` và tạo ràng buộc loại trừ bằng `migrationBuilder.Sql` (Npgsql EF Core chưa có API cho exclusion constraint):
   ```sql
   ALTER TABLE booking_sessions
       ADD CONSTRAINT ex_booking_sessions_tutor_no_overlap
       EXCLUDE USING gist (
           tutor_profile_id WITH =,
           tstzrange(starts_at, ends_at, '[)') WITH &&
       )
       WHERE (status = 'Scheduled');
   ```
   Khoảng nửa mở `[)` cho phép hai buổi chạm mép (16:00–17:30 và 17:30–19:00). Chỉ buổi `Scheduled` bị ràng buộc: buổi đã huỷ/hoàn thành/vắng mặt không giữ chỗ.
3. Handler `CreateBooking` vẫn **kiểm trước** bằng truy vấn để trả lỗi đẹp trong trường hợp thường gặp (409 `booking.slot_taken`); ràng buộc CSDL là **chốt cuối**. Vi phạm (SQLSTATE `23P01`) được Infrastructure dịch thành exception riêng rồi handler trả cùng mã 409 `booking.slot_taken`.
4. Test tích hợp: chèn hai buổi chồng giờ cùng gia sư → `23P01`; buổi `Cancelled` chồng giờ được; hai request `POST /api/bookings` song song cùng khung → đúng một 201, một 409.

## Phương án đã loại
- **Chỉ kiểm bằng code:** race condition như trên.
- **Khoá advisory (`pg_advisory_xact_lock(tutor_id)`)**: đúng nhưng mọi đường ghi phải nhớ lấy khoá; quên một chỗ (seed, job, tính năng đổi lịch sau này) là hỏng âm thầm.
- **Mức cô lập SERIALIZABLE**: đúng nhưng phải viết vòng thử lại cho lỗi `40001` ở mọi handler liên quan, tăng xung đột giả với tải đọc lớn.
- **Khoá dòng `tutor_profiles … FOR UPDATE`**: tuần tự hoá mọi lượt đặt của một gia sư, cùng nhược điểm "phải nhớ" như khoá advisory.
- **Unique index trên (`tutor_profile_id`, `starts_at`)**: chỉ chặn trùng giờ bắt đầu, không chặn chồng khoảng (90 phút lúc 17:00 và 60 phút lúc 17:30).

## Hệ quả
- Bảo đảm toàn vẹn nằm ở CSDL, độc lập với code ứng dụng; vẫn qua migration (có `Down` xoá ràng buộc và extension).
- Cần extension `btree_gist` — có sẵn trên PostgreSQL 17 Docker và Neon.
- Cập nhật trạng thái buổi (huỷ → `Cancelled`) giải phóng chỗ ngay vì ràng buộc có điều kiện `WHERE`.
- **Lỗ hổng còn lại:** quy tắc "học viên không có hai buổi `Scheduled` chồng giờ" (D3, mã `booking.student_conflict`) **chỉ kiểm ở handler**, không có ràng buộc CSDL. Hai request song song của cùng một học viên tới hai gia sư khác nhau cùng giờ có thể cùng thành công. Rủi ro thấp (chính học viên tự gây ra, không ảnh hưởng người khác, gia sư vẫn phải xác nhận) nên chấp nhận ở giai đoạn này. Nếu cần chặn tuyệt đối: thêm `student_id` vào `booking_sessions` và ràng buộc loại trừ thứ hai tương tự.
- Thêm cột phi chuẩn hoá `tutor_profile_id` phải luôn khớp `bookings.tutor_profile_id`; chỉ aggregate `Booking` tạo buổi nên giữ được bất biến này.

## Bổ sung (2026-11-05): deadlock khi đặt song song
- **Hiện tượng:** test `Create_ParallelSameSlot_ExactlyOneSucceeds_Others409` thỉnh thoảng fail — một số request trả 500. Log: `40P01 deadlock detected … while checking exclusion constraint on tuple … in relation "booking_sessions"`. Với exclusion constraint, mỗi INSERT chèn mục index GiST trước rồi mới kiểm; hai INSERT chồng giờ chưa commit thấy nhau và chờ nhau → PostgreSQL huỷ một bên bằng `40P01` (không phải `23P01`). Execution strategy của Npgsql còn bọc lỗi tạm thời này trong `InvalidOperationException`, nên không nhánh `catch` nào bắt được.
- **Quyết định:** `CreateBooking` chạy kiểm trùng + lưu trong một giao dịch, sau khi lấy `pg_advisory_xact_lock` theo gia sư rồi theo học viên (`IBookingRepository.LockSchedulesAsync`, thứ tự cố định nên không tạo vòng chờ). Các lượt đặt cùng gia sư/học viên chạy tuần tự: bên sau thấy buổi đã commit → 409 `booking.slot_taken`, không còn deadlock; khoá theo học viên cũng đóng lỗ hổng `booking.student_conflict` khi đặt song song. Exclusion constraint vẫn là chốt cuối cho mọi đường ghi khác (nên nhược điểm "phải nhớ lấy khoá" ở trên không làm mất toàn vẹn). `AppDbContext` dịch `40P01`/`40001` (cả dạng bị bọc) thành `TransientDatabaseConflictException` → 409 `booking.concurrency_conflict` thay vì 500.

## Bổ sung (2026-11-05, sau review bảo mật): chiếm giữ lịch bằng lịch chờ, concurrency hồ sơ gia sư
- **Chiếm giữ lịch:** buổi của lịch `Pending` cũng giữ chỗ trong exclusion constraint, nên một học viên có thể đặt hàng loạt lịch chờ để khoá khung rảnh của gia sư. Biện pháp: (1) trong cùng giao dịch đã khoá advisory theo học viên, `CreateBooking` đếm lịch chờ còn hiệu lực của học viên — tối đa `Booking:MaxPendingPerStudent` (3) và `Booking:MaxPendingPerTutor` (1) với cùng gia sư, vượt ⇒ 409 `booking.too_many_pending` (khoá học viên nên request song song không cùng lọt); (2) rate limit `POST /api/bookings` theo `sub` của JWT (fallback IP), mục `RateLimiting:BookingCreate` (10/phút) — `UseRateLimiter` chuyển ra sau `UseAuthentication`; (3) lịch chờ hết hạn sau `Booking:PendingTtlHours` (48) giờ không phản hồi **hoặc** khi buổi đầu tới giờ (`Booking.IsExpiredAt` dùng `CreatedAt`, miền tự gán lúc tạo), `Confirm` từ chối lịch đã hết hạn, job nền giải phóng chỗ.
- **Huỷ lịch và buổi đã qua giờ:** huỷ lịch `Confirmed` chỉ huỷ buổi bắt đầu sau thời điểm huỷ; buổi đã tới giờ chưa chốt giữ `Scheduled` (vẫn chiếm chỗ trong quá khứ — vô hại) để gia sư `complete`/`no-show` trên booking `Cancelled`.
- **`tutor_profiles.xmin`:** hồ sơ gia sư cũng dùng `xmin` làm concurrency token (migration `TutorProfileConcurrencyToken`), `AppDbContext` "chạm" hồ sơ cha khi môn/bằng cấp/lịch rảnh đổi. Hai lần thay lịch rảnh hay tải bằng song song không trộn dữ liệu và không vượt 10 bằng — bên sau nhận 409 `tutor.concurrency_conflict`. `GetForRatingUpdateAsync` chọn kèm `xmin` (`SELECT *, xmin … FOR NO KEY UPDATE`; đọc sau khi khoá nên luôn mới nhất). `GlobalExceptionHandler` là lưới an toàn: `ConcurrencyConflictException`/`TransientDatabaseConflictException` chưa được handler dịch ⇒ 409 `concurrency_conflict` thay vì 500.
