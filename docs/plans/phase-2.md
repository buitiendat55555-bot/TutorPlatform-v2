# Giai đoạn 2 — Nghiệp vụ gia sư: Kế hoạch triển khai

> **Cho agent thực thi:** làm lần lượt từng task (subagent-driven, giao `backend-dotnet`). Mỗi task: test trước → code → test xanh → commit. Task sau phụ thuộc task trước (cùng sửa DbContext/migration) nên **chạy tuần tự**.

**Mục tiêu:** Hồ sơ gia sư hoàn chỉnh (môn/cấp, bằng cấp upload, video giới thiệu) + admin duyệt; tìm kiếm/lọc/sắp xếp/phân trang; lịch rảnh hằng tuần; đặt lịch đơn lẻ và định kỳ; xác nhận/từ chối/huỷ theo chính sách; hoàn thành buổi học; đánh giá; nhắc lịch bằng background job.

**Tiêu chí xong (ROADMAP):** Luồng *tìm → đặt → hoàn thành → đánh giá* chạy qua API — có một integration test end-to-end (`Phase2FlowTests`) đi trọn luồng.

**Kế hoạch được tự duyệt** (người dùng uỷ quyền 2026-11-04: tự chọn phương án tốt nhất, ghi lý do). Các quyết định và lý do ở mục dưới.

## Quyết định thiết kế (đã tự duyệt)

| # | Vấn đề | Phương án chọn | Lý do / phương án bị loại |
|---|---|---|---|
| D1 | Chống đặt trùng giờ khi 2 học viên đặt cùng lúc | `booking_sessions` lưu thêm `tutor_profile_id`; **exclusion constraint** PostgreSQL `EXCLUDE USING gist (tutor_profile_id WITH =, tstzrange(starts_at, ends_at) WITH &&) WHERE (status = 'Scheduled')` (cần `btree_gist`), tạo trong EF migration bằng `migrationBuilder.Sql`. Vi phạm (SQLSTATE `23P01`) → 409 `booking.slot_taken`. Handler vẫn kiểm trước để trả lỗi đẹp. | Kiểm bằng code thuần có race condition; khoá advisory/serializable phức tạp và dễ quên. Ràng buộc ở CSDL là bảo đảm cuối cùng, vẫn đúng quy tắc "schema chỉ đổi bằng migration". |
| D2 | Lịch rảnh | Khung giờ **hằng tuần** theo giờ địa phương (`day_of_week`, `start_time`, `end_time` kiểu `time`), thay cả tập bằng `PUT`. Quy đổi UTC qua `TimeZoneInfo` `Asia/Ho_Chi_Minh` (IANA, chạy được cả Windows/Linux trên .NET 10). | Lưu từng ngày cụ thể tốn dữ liệu và khó cho định kỳ; ngoại lệ ngày nghỉ để backlog. |
| D3 | Đặt lịch định kỳ | Một `Booking` có nhiều `BookingSession`. Định kỳ = buổi đầu + lặp **mỗi tuần** `weeks` lần (2–12). Thời lượng 60–180 phút, bước 30 phút; bắt đầu ≥ 2 giờ sau hiện tại, tối đa 60 ngày tới. Mọi buổi phải nằm trọn trong một khung rảnh và không trùng buổi `Scheduled` khác của gia sư **hoặc của chính học viên**. | Mô hình booking–session cho phép huỷ/hoàn thành/nhắc từng buổi và giải ngân từng buổi ở giai đoạn 3. |
| D4 | Giá | Chốt `hourly_rate` lúc đặt; tiền mỗi buổi = `round(rate × phút / 60)` VND (làm tròn AwayFromZero), `total_amount` = tổng. `decimal`. | Gia sư đổi giá sau không ảnh hưởng lịch đã đặt. |
| D5 | Trạng thái booking | `Pending` (chờ gia sư) → `Confirmed` / `Rejected`; `Pending`/`Confirmed` → `Cancelled`; `Confirmed` → `Completed` khi không còn buổi `Scheduled` và có ≥ 1 buổi `Completed`. Pending quá hạn (buổi đầu đã qua) → job tự `Expired`. Giai đoạn 3 chèn bước thanh toán giữa `Pending` và `Confirmed` mà không phá trạng thái hiện có. | Đủ cho tiêu chí, mở rộng được. |
| D6 | Chính sách huỷ | Học viên huỷ `Pending` bất kỳ lúc nào; huỷ `Confirmed` chỉ khi buổi `Scheduled` sớm nhất còn ≥ 24 giờ (cấu hình `Booking:FreeCancellationHours`) — nếu không 400 `booking.cancellation_window_passed`. Gia sư huỷ `Confirmed` bất kỳ lúc nào nhưng **bắt buộc lý do**. Huỷ ⇒ mọi buổi `Scheduled` tương lai → `Cancelled`; buổi đã hoàn thành giữ nguyên (giai đoạn 3 dựa vào đây để hoàn tiền phần còn lại). | Đơn giản, công bằng, dễ kiểm thử. Huỷ từng buổi lẻ để backlog. |
| D7 | Hoàn thành buổi | Gia sư đánh dấu `Completed` sau `ends_at`; có thể đánh `NoShow` (học viên vắng). | Giai đoạn 3 thêm tự xác nhận sau 24h cho escrow. |
| D8 | Đánh giá | Học viên, khi booking có ≥ 1 buổi `Completed`, **một đánh giá / booking** (unique `booking_id`), sao 1–5, nhận xét ≤ 2000 ký tự; cập nhật `rating_average` (numeric(3,2)) và `review_count` trên `tutor_profiles` trong cùng giao dịch, tính lại bằng aggregate từ bảng `reviews` (không cộng dồn để tránh lệch). | Lịch định kỳ 12 tuần không phải chờ hết mới đánh giá được. |
| D9 | Nhắc lịch | `SendSessionRemindersCommand` (Application, unit test được) + `BackgroundService` dùng `PeriodicTimer` (mặc định 5 phút, `Reminders:Enabled`, tắt trong môi trường Testing) gửi email cho học viên và gia sư với buổi `Scheduled` của booking `Confirmed` bắt đầu trong 24h tới và `reminder_sent = false`; đặt cờ sau khi gửi. Cùng job: chuyển `Pending` quá hạn → `Expired`. | Không thêm Hangfire/Quartz (thêm hạ tầng, bảng). Chạy nhiều instance: dùng `UPDATE ... WHERE reminder_sent = false` theo lô để tránh gửi đôi — chấp nhận được cho đồ án (ghi ADR). Thông báo realtime/push để giai đoạn 4. |
| D10 | Upload bằng cấp | `IFileStorage` (Application) + `LocalFileStorage` (thư mục `uploads/`, ngoài wwwroot) — Cloudinary để giai đoạn 8. Chỉ PDF/JPEG/PNG, kiểm **magic bytes** (không tin Content-Type), ≤ 5 MB, tối đa 10 file/gia sư, tên lưu là GUID. **Không phục vụ tĩnh**: tải qua endpoint có phân quyền (chủ hồ sơ hoặc Admin). | Bằng cấp là dữ liệu cá nhân → không công khai URL. |
| D11 | Video giới thiệu | Lưu URL (https, chỉ YouTube/Vimeo) thay vì upload video. | Tiết kiệm lưu trữ miễn phí; nhúng dễ ở web/mobile. |
| D12 | Sửa hồ sơ | Upsert `PUT /api/tutors/me/profile`. Hồ sơ `Rejected` sửa ⇒ quay về `Pending` (nộp lại). Hồ sơ `Approved` sửa vẫn `Approved` (giá/giới thiệu không cần duyệt lại). Chỉ hồ sơ `Approved` xuất hiện ở tìm kiếm và nhận đặt lịch. | Tránh admin phải duyệt lại mỗi lần đổi giá. |
| D13 | Tìm kiếm | Lọc bằng LINQ/SQL thường (index `status`, `hourly_rate`, `rating_average`); từ khoá `q` dùng `ILIKE` trên họ tên/giới thiệu với `unaccent` **không** dùng (giữ đơn giản) — tìm theo ngôn ngữ tự nhiên bằng embedding để giai đoạn 7. Sắp xếp: `rating` (mặc định), `price_asc`, `price_desc`, `experience`, `newest`. | Full-text tiếng Việt cần extension/cấu hình thêm, không đáng ở giai đoạn này. |
| D14 | Họ tên gia sư trong kết quả | Đọc qua interface `IUserDirectory` (Application) — Infrastructure join bảng `users` — giữ Application không phụ thuộc Identity. | Theo ADR 0003. |

### Điều chỉnh khi thực thi (tự duyệt)
- D5: booking hết buổi `Scheduled` → `Completed` kể cả khi toàn `NoShow` (tránh ngõ cụt), nhưng khi đó không đánh giá được (`CanBeReviewed` cần ≥ 1 buổi `Completed`). `Confirm(now)` từ chối nếu buổi đầu đã tới giờ. `weeks = 1` là lịch đơn lẻ.
- D6 (sửa sau review): huỷ lịch `Confirmed` chỉ huỷ buổi `Scheduled` bắt đầu sau thời điểm huỷ; buổi đã tới/qua giờ mà gia sư chưa chốt giữ `Scheduled` để gia sư vẫn `complete`/`no-show` được trên booking `Cancelled` (booking giữ `Cancelled`, không chuyển `Completed`). Cửa sổ 24h tính từ buổi `Scheduled` sắp tới sớm nhất (`StartsAt > now`). Lịch đã xác nhận không còn buổi sắp tới: học viên → 400 `booking.cancellation_window_passed`, gia sư → 409 `booking.no_upcoming_sessions`. Huỷ lịch `Pending` vẫn huỷ mọi buổi. Gia sư cũng được huỷ `Pending` (bắt buộc lý do).
- Chống chiếm giữ lịch (sau review): tối đa `Booking:MaxPendingPerStudent` (3) lịch chờ/học viên, 1 lịch chờ/gia sư (409 `booking.too_many_pending`), rate limit `POST /api/bookings` theo người dùng, lịch chờ hết hạn sau `Booking:PendingTtlHours` (48) giờ không phản hồi. `tutor_profiles` có concurrency token `xmin` (409 `tutor.concurrency_conflict`). Xem ADR 0004/0005 mục bổ sung.
- `FileSignature` đặt ở Application (handler cần kiểm magic bytes).

## Ràng buộc chung (giữ như giai đoạn 1)
- Endpoint chỉ gửi Command/Query; nghiệp vụ trong Domain/handler. Mọi endpoint có `RequireAuthorization` + policy hoặc `AllowAnonymous()` rõ ràng; kiểm tra sở hữu (IDOR): gia sư chỉ thao tác booking của mình, học viên chỉ của mình, Admin xem được tất cả.
- Lỗi `ProblemDetails`, mã lỗi tiền tố module (`tutor.*`, `booking.*`, `review.*`, `file.*`). Chuỗi hiển thị trong file resx.
- Thời gian `DateTimeOffset` UTC qua `TimeProvider`; tiền `decimal` `numeric(18,2)`.
- Schema chỉ qua EF migration (một migration `Phase2TutorBusiness`, có thể tách nhỏ nếu cần); đọc lại file migration sinh ra.
- Test: unit (Domain + handler), integration (endpoint, Testcontainers). Máy dev: thử `dotnet test` trên host, bị Smart App Control chặn thì `bash backend/scripts/test-in-docker.sh`.

---

### Task 1: Domain giai đoạn 2 + ERD
**Files:** `Domain/Tutors/{TutorProfile (mở rộng), TutorCertificate, TutorAvailability}.cs`, `Domain/Bookings/{Booking, BookingSession, BookingStatus, BookingType, SessionStatus, BookingPolicy}.cs`, `Domain/Reviews/Review.cs`, resx DomainMessages; `docs/erd.md` (cập nhật cột thực tế GD2).
- `TutorProfile`: `IntroVideoUrl` (+ `SetIntroVideo`), `RatingAverage`, `ReviewCount`, `ApplyRating(avg, count)`, `Resubmit()` (Rejected → Pending), `AddCertificate/RemoveCertificate` (≤ 10), `ReplaceAvailability(IEnumerable<(DayOfWeek, TimeOnly, TimeOnly)>)` (start < end, bước 30 phút, không chồng lấn trong cùng ngày, ≤ 50 khung), `IsAvailable(DateTimeOffset start, DateTimeOffset end, TimeZoneInfo tz)`.
- `Booking.Create(studentId, tutor, subjectId, gradeLevelId, mode, firstStart, durationMinutes, weeks, now, tz)` kiểm D3/D4 (tutor Approved, dạy môn+cấp đó, mode tương thích, trong lịch rảnh). `Confirm/Reject(reason)/Cancel(by, reason, now, policy)/CompleteSession(id, now)/MarkNoShow(id, now)/Expire(now)`, `CanBeReviewed`.
- `Review.Create(booking, studentId, rating, comment)`.
- [ ] Test trước: mọi bất biến và chuyển trạng thái (đúng + sai), tính tiền 90 phút với giá lẻ, định kỳ 4 tuần sinh 4 buổi cách 7 ngày, ngoài khung rảnh bị từ chối, chính sách 24h.
- [ ] Commit `feat(domain): ho so gia su mo rong, lich ranh, dat lich va danh gia`.

### Task 2: Persistence + migration + lưu file + danh mục
**Files:** `Infrastructure/Persistence/Configurations/{Tutor,Booking,Review}Configurations.cs`, `IAppDbContext` (+ `TutorCertificates`, `TutorAvailabilities`, `Bookings`, `BookingSessions`, `Reviews`), migration `Phase2TutorBusiness` (+ `btree_gist`, exclusion constraint D1, index `booking_sessions(starts_at) WHERE status='Scheduled'`, unique `reviews.booking_id`), `Application/Common/Abstractions/{IFileStorage,IUserDirectory}.cs`, `Infrastructure/Files/{LocalFileStorage,FileStorageOptions,FileSignature}.cs`, `Infrastructure/Identity/UserDirectory.cs`; `Application/Catalog/{ListSubjects,ListGradeLevels}`, `Api/Endpoints/CatalogEndpoints.cs` (`GET /api/catalog/subjects`, `/grade-levels`, ẩn danh).
- [ ] Test: MigrationTests (extension `btree_gist`, không pending changes), chèn 2 buổi chồng giờ cùng gia sư → `23P01`; buổi `Cancelled` chồng giờ được; `LocalFileStorage` lưu/đọc/xoá, chặn path traversal; `FileSignature` nhận diện PDF/PNG/JPEG, từ chối file giả đuôi; catalog endpoint 200.
- [ ] Commit `feat(infra): migration giai doan 2, luu file cuc bo va API danh muc`.

### Task 3: Hồ sơ gia sư tự phục vụ + bằng cấp + lịch rảnh + admin duyệt
**Endpoints:**
| Method | Route | Quyền |
|---|---|---|
| GET/PUT | `/api/tutors/me/profile` | Tutor (upsert, D12) |
| PUT | `/api/tutors/me/subjects` | Tutor — thay tập `[{subjectId, gradeLevelId}]` (1–20) |
| GET/PUT | `/api/tutors/me/availability` | Tutor — thay tập khung rảnh |
| POST | `/api/tutors/me/certificates` | Tutor — multipart (`title`, `file`), D10, `DisableAntiforgery` + giới hạn body 5 MB |
| DELETE | `/api/tutors/me/certificates/{id}` | Tutor (chỉ của mình) |
| GET | `/api/tutors/me/certificates/{id}/file` | Tutor chủ hồ sơ |
| GET | `/api/admin/tutors?status=&page=&pageSize=` | Admin |
| GET | `/api/admin/tutors/{id}` | Admin (kèm danh sách bằng cấp) |
| GET | `/api/admin/tutors/{id}/certificates/{certId}/file` | Admin |
| POST | `/api/admin/tutors/{id}/approve`, `/reject` (`{reason}`) | Admin |
- [ ] Test trước: Student gọi `/api/tutors/me/*` → 403; tạo hồ sơ → `Pending`; môn/cấp không tồn tại → 400; upload file `.pdf` giả (nội dung exe) → 400 `file.invalid_type`, > 5 MB → 413/400; gia sư A không tải/xoá được bằng của gia sư B (404); admin duyệt/từ chối; sửa hồ sơ Rejected → Pending; khung rảnh chồng lấn → 400.
- [ ] Commit `feat(tutor): ho so gia su, bang cap, lich ranh va admin duyet`.

### Task 4: Tìm kiếm + hồ sơ công khai + lịch bận
**Endpoints (ẩn danh):** `GET /api/tutors?subjectId&gradeLevelId&minRate&maxRate&minRating&mode&area&q&sort&page&pageSize` → `PagedResult<TutorSummaryDto>` (chỉ Approved); `GET /api/tutors/{id}` → chi tiết (môn/cấp, lịch rảnh, video, rating — **không** bằng cấp/file); `GET /api/tutors/{id}/reviews?page&pageSize`; `GET /api/tutors/{id}/busy?from&to` (≤ 31 ngày) → các khoảng bận (chỉ thời gian, không lộ học viên).
- [ ] Test trước: lọc từng tiêu chí + kết hợp, sắp xếp, phân trang, hồ sơ Pending/Rejected không xuất hiện và chi tiết trả 404, `minRate > maxRate` → 400, `busy` khoảng quá dài → 400.
- [ ] Commit `feat(tutor): tim kiem, loc gia su va ho so cong khai`.

### Task 5: Đặt lịch
**Endpoints:** `POST /api/bookings` (Student; `{tutorId, subjectId, gradeLevelId, mode, startsAt, durationMinutes, weeks?}` → 201 + Location); `GET /api/bookings?as=student|tutor&status&page&pageSize` (của mình); `GET /api/bookings/{id}` (học viên/gia sư của booking hoặc Admin, còn lại 404); `POST /api/bookings/{id}/confirm`, `/reject` (Tutor chủ); `POST /api/bookings/{id}/cancel` (học viên hoặc gia sư của booking, `{reason}`); `POST /api/bookings/{id}/sessions/{sessionId}/complete`, `/no-show` (Tutor chủ).
- [ ] Test trước: đặt đơn → 201 Pending, tổng tiền đúng; định kỳ 4 tuần → 4 buổi; ngoài lịch rảnh → 400; trùng buổi đã có → 409; **2 request song song cùng khung giờ → đúng 1 thành công** (D1); học viên khác xem booking → 404; gia sư khác confirm → 404; huỷ trong 24h → 400; gia sư huỷ không lý do → 400; complete trước giờ kết thúc → 400; tự đặt lịch mình (gia sư cũng là học viên? — vai trò khác nhau nên chặn bởi policy).
- [ ] Commit `feat(booking): dat lich don va dinh ky, xac nhan, huy va hoan thanh buoi hoc`.

### Task 6: Đánh giá
**Endpoints:** `POST /api/bookings/{id}/review` (Student chủ booking; `{rating, comment}` → 201).
- [ ] Test trước: booking chưa có buổi hoàn thành → 400 `review.not_allowed`; đánh giá lần 2 → 409; rating 0/6 → 400; `rating_average`/`review_count` cập nhật đúng sau nhiều đánh giá; review hiện ở `GET /api/tutors/{id}/reviews` kèm tên học viên rút gọn.
- [ ] Commit `feat(review): danh gia gia su sau buoi hoc`.

### Task 7: Nhắc lịch (background job)
**Files:** `Application/Bookings/Reminders/SendSessionRemindersCommand.cs`, `Application/Bookings/ExpirePending/...` (hoặc gộp), mẫu email tiếng Việt (resx, giờ hiển thị Asia/Ho_Chi_Minh), `Infrastructure/BackgroundJobs/{BookingMaintenanceWorker,ReminderOptions}.cs`.
- [ ] Test trước: unit với `FakeTimeProvider` — buổi trong 24h được nhắc đúng 1 lần cho cả 2 bên; buổi > 24h / booking Pending / đã nhắc thì không; Pending quá hạn → Expired. Integration: chạy command với `FakeEmailSender` bắt đúng mail.
- [ ] Commit `feat(booking): nhac lich buoi hoc va het han lich cho xac nhan`.

### Task 8: Luồng end-to-end, seed demo, client web, tài liệu
- [ ] `IntegrationTests/Flows/Phase2FlowTests.cs`: gia sư tạo hồ sơ + môn + lịch rảnh → admin duyệt → học viên tìm thấy qua `/api/tutors?subjectId=` → đặt định kỳ 2 tuần → gia sư confirm → (FakeTimeProvider tiến giờ) gia sư complete buổi 1 → học viên review → rating hiển thị trên hồ sơ công khai.
- [ ] Seed demo: lịch rảnh, môn/cấp cho gia sư demo đã duyệt, vài booking + review mẫu (idempotent).
- [ ] `cd web && npm run gen:api` cập nhật client; lint + tsc xanh.
- [ ] ADR `0004-chong-dat-trung-lich-bang-exclusion-constraint.md`; README mục API giai đoạn 2.
- [ ] Commit `test(flow): luong tim dat hoan thanh danh gia` / `docs: ...`.

### Sau các task
`qa-tester` bổ sung test thiếu; `code-reviewer` + `security-auditor` review toàn nhánh (IDOR, upload file, path traversal, lộ dữ liệu cá nhân ở API công khai); sửa Nghiêm trọng/High; `/check`; ☑ ROADMAP; ghi `docs/PROGRESS.md`; PR → CI xanh → merge.

## Backlog (không làm ở giai đoạn này)
Ngày nghỉ/ngoại lệ lịch rảnh; huỷ từng buổi lẻ; đổi lịch (reschedule); tìm kiếm không dấu/full-text; thông báo realtime (GD4); thanh toán trước khi confirm (GD3).
