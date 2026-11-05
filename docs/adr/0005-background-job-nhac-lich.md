# ADR 0005 — Job nền nhắc lịch bằng BackgroundService + PeriodicTimer

- Trạng thái: Chấp nhận
- Ngày: 2026-11-05
- Giai đoạn: 2 (Nghiệp vụ gia sư) — quyết định D9 trong `docs/plans/phase-2.md`

## Bối cảnh
Cần hai việc định kỳ: (1) gửi email nhắc cho học viên và gia sư trước buổi học `Scheduled` của lịch `Confirmed` (mặc định 24 giờ trước), mỗi buổi một lần; (2) chuyển lịch `Pending` mà buổi đầu đã tới giờ sang `Expired`. Hạ tầng phải miễn phí và `docker compose up` chạy được; bản demo chạy một instance trên Render Free nhưng không được gửi đôi nếu sau này chạy nhiều instance.

## Quyết định
1. Nghiệp vụ nằm ở Application, unit test được: `SendSessionRemindersCommand` và `ExpirePendingBookingsCommand` (giờ hiện tại lấy từ `TimeProvider`, mẫu email tiếng Việt trong resx, giờ hiển thị `Asia/Ho_Chi_Minh`).
2. `BookingMaintenanceWorker : BackgroundService` (Infrastructure) dùng `PeriodicTimer(Interval, TimeProvider)`, mỗi nhịp tạo scope DI riêng cho từng command; lỗi một nhịp chỉ ghi log, không làm dừng host. Cấu hình mục `Reminders`: `Enabled` (tắt trong môi trường Testing — test gọi command trực tiếp), `Interval` (mặc định 5 phút, 10 giây – 1 giờ), `LeadTime` (24 giờ, 1 giờ – 7 ngày), `BatchSize` (100).
3. **Chống gửi đôi bằng `xmin`**: handler đánh dấu `reminder_sent = true` cho cả lô và **lưu trước khi gửi** email. `bookings` dùng cột hệ thống `xmin` làm concurrency token, và `AppDbContext` luôn "chạm" booking cha khi một buổi con đổi, nên câu UPDATE kèm điều kiện `xmin`. Nếu instance khác (hoặc thao tác khác như huỷ) đã sửa cùng booking trước, lần lưu ném `ConcurrencyConflictException`, cả lô (một giao dịch) bị bỏ qua và không gửi gì. Gửi lỗi thì bỏ đánh dấu (`ClearReminderSent`) để nhịp sau thử lại.

## Phương án đã loại
- **Hangfire / Quartz.NET**: có dashboard, retry, cluster nhưng thêm package, bảng CSDL riêng và cấu hình; quá mức cho hai việc định kỳ đơn giản của đồ án.
- **Cron ngoài (GitHub Actions, cron của Render)**: Render Free không có cron job miễn phí; gọi endpoint từ ngoài cần thêm cơ chế xác thực máy-máy.
- **`System.Threading.Timer` tự quản**: dễ chồng nhịp khi một lượt chạy lâu; `PeriodicTimer` chờ tuần tự và nhận `TimeProvider` (test được bằng `FakeTimeProvider`).
- **Gửi trước rồi mới đánh dấu**: tiến trình chết sau khi gửi mà chưa lưu ⇒ nhịp sau gửi lại (at-least-once, gây gửi đôi), và nhiều instance cùng đọc một buổi sẽ cùng gửi.

## Hệ quả
- Không thêm hạ tầng; job chạy trong cùng tiến trình API (Render Free ngủ khi không có request ⇒ nhắc có thể trễ tới lần thức dậy — chấp nhận cho demo).
- **Đánh đổi at-most-once**: nếu tiến trình chết giữa bước "giữ chỗ" (đã lưu `reminder_sent = true`) và bước gửi, buổi đó không được nhắc. Chấp nhận được với email nhắc (không phải dữ liệu tiền); thông báo realtime/push ở giai đoạn 4 bổ sung kênh khác.
- Xung đột `xmin` làm bỏ cả lô của nhịp đó; nhịp sau (5 phút) xử lý lại các buổi còn `reminder_sent = false`.
- Job hết hạn lịch chờ dùng cùng cơ chế concurrency: nếu gia sư vừa xác nhận đúng lúc job chạy, một bên nhận xung đột và trạng thái cuối nhất quán.

## Bổ sung (2026-11-05, sau review)
- **Hết hạn lịch chờ** có thêm điều kiện thời hạn phản hồi: `Pending` quá `Booking:PendingTtlHours` (mặc định 48) giờ kể từ lúc đặt cũng chuyển `Expired`, kể cả khi buổi đầu còn xa (`GetExpiredPendingAsync(now, createdBefore, max)`). Xem bổ sung của ADR 0004.
- **Chọn lô nhắc lịch** theo buổi đến hạn sớm nhất (trước đây theo id booking) để khi tồn đọng nhiều hơn `BatchSize`, buổi gần giờ nhất được nhắc trước.
- **Thiếu thông tin bên tham gia** (tài khoản/hồ sơ không còn): giữ cờ `reminder_sent` và đếm vào `Abandoned`, không bỏ cờ để thử lại vô hạn mỗi nhịp; chỉ lỗi gửi mail mới bỏ cờ để thử lại.
- Buổi `Scheduled` còn lại trên booking `Cancelled` luôn đã qua giờ nên không lọt vào cửa sổ nhắc (job chỉ xét booking `Confirmed`).
