# Rà soát toàn hệ thống (2026-11-13)

Tổng hợp hai phần do agent fable thực hiện trên nhánh `chat-luong-ra-soat-toan-he-thong`.

| Mức | Mã/kiến trúc | Bảo mật |
|---|---|---|
| Nghiêm trọng | 0 | 0 |
| Cao | 1 (C1: thanh toán sau khi lịch hết hạn, UI báo thành công) | 0 |
| Trung bình | 5 | 1 |
| Thấp | 9 | 9 |

**Trạng thái xử lý** (cập nhật 2026-11-15):

| Mục | Trạng thái | Commit |
|---|---|---|
| C1 (thanh toán sau khi lịch hết hạn, UI báo thành công) | Đã sửa: `PaymentDto.Outcome` ở backend; web và mobile báo "Đã nạp vào ví" | backend `17f535f`, web `a5c6405`, mobile `2fd1f81` |
| M1 của phần mã/kiến trúc (rò hạn mức chat khi huỷ lúc chờ cổng sinh) | Đã sửa | `17f535f` |
| Mọi mục còn lại (Trung bình, Thấp của cả hai phần, kể cả M1 bảo mật về refresh token trong `localStorage`) | Backlog, không chặn; liệt kê ở mục "Backlog sau rà soát" cuối tệp | — |

Số hiệu M1 xuất hiện hai lần: M1 của phần mã/kiến trúc (hạn mức chat, đã sửa) khác M1 của phần bảo mật lần hai (refresh token web, chưa sửa, chấp nhận rủi ro theo ADR 0002/0010).

---

# Rà soát mã và kiến trúc toàn hệ thống (độ đúng + kiến trúc)

Ngày: 2026-11-13. Nhánh `chat-luong-ra-soat-toan-he-thong` (mã tại commit `f3828f2`, main sau PR #11). Người thực hiện: subagent `code-reviewer` (chỉ đọc mã, không sửa mã sản phẩm, không chạy thử trong Docker). Bảo mật đã có ở `docs/security-audit-phase-8.md` — tài liệu này không lặp, chỉ tham chiếu khi cần.

## 1. Phạm vi

- **Backend** (`backend/src`, ~30 000 dòng, 381 tệp): ranh giới Domain/Application/Infrastructure/Api, CQRS + `Result`, giao dịch (`EfUnitOfWork`), đồng thời (xmin, advisory lock, exclusion constraint), sổ cái ghi sổ kép, luồng đặt lịch → thanh toán (VNPay/IPN/ví) → xác nhận/huỷ/hoàn tiền → chốt buổi → khiếu nại → giải ngân → rút tiền, job nền (nhắc lịch, hết hạn, tự hoàn thành, giải ngân), SignalR (3 hub, phát sau commit), trợ giảng AI (SSE, hạn mức, cổng đồng thời, kiểm duyệt, lưu tin dở), migrations.
- **Web** (`web/src`): `apiFetch` + refresh single-flight đa tab, bộ đọc SSE, `useAssistantStream`, `hubManager`, cache/invalidation TanStack Query (booking, chat, thông báo), lưới tuần đặt lịch, quy tắc huỷ/khiếu nại/vào lớp nhân bản ở client, trang kết quả thanh toán.
- **Mobile** (`mobile/lib`): `TokenRefresher` + `AuthInterceptor`, `sse_parser`, `AiThreadController`, `HubManager`, WebView thanh toán + `PaymentPoll`, `slot_grid`, `booking_rules`, DTO Dart (enum, `MoneyConverter`).
- **Giữa các lớp**: enum/DTO/mã lỗi so với `docs/ai-contract.md`, `docs/realtime-contract.md`, `web/src/api/generated/schema.ts` và DTO Dart; múi giờ; tiền VND; phân trang; trạng thái booking/payment.

## 2. Phương pháp

Đọc mã theo luồng nghiệp vụ (không theo tệp), đối chiếu từng chuyển trạng thái trong `Booking`/`BookingSession` với handler, journal sổ cái và với quy tắc hiển thị ở web/mobile; đối chiếu enum backend với `schema.ts` và Dart; đối chiếu hợp đồng SSE/hub với bộ đọc ở client. Mỗi phát hiện ghi tệp:dòng, kịch bản tái hiện, mức độ, cách sửa. Điểm không đọc hết/không chạy được ghi rõ "chưa xác minh". Không chạy test/Docker trong lần rà này (số test gần nhất ở `docs/PROGRESS.md`: 2136 pass).

## 3. Tổng hợp

| Mức | Số lượng |
|---|---|
| Nghiêm trọng | 0 |
| Cao | 1 |
| Trung bình | 5 |
| Thấp | 9 |

## 4. Phát hiện

### Nghiêm trọng
Không có.

### Cao

**C1. Thanh toán cổng thành công nhưng lịch không còn nhận tiền (tiền vào ví) — `PaymentDto` không phân biệt, client báo "Thanh toán thành công" cho lịch đã hết hạn.**
- Backend: `backend/src/TutorPlatform.Application/Payments/Callbacks/HandlePaymentIpnCommand.cs:149-193` — IPN `00` luôn `payment.MarkSucceeded`; nếu `booking.MarkPaid` ném (lịch `Expired`/`Cancelled`/đã trả bằng ví/buổi đầu đã tới giờ) thì ghi journal `DepositToWallet` (đúng về tiền) nhưng `payments.status` vẫn là `Succeeded`. `backend/src/TutorPlatform.Application/Payments/Common/PaymentDtos.cs:9-19` — `PaymentDto` chỉ có `status`, không có kết quả nghiệp vụ.
- Client: `web/src/features/payments/pages/PaymentResultPage.tsx:69-85` và `mobile/lib/features/payments/presentation/payment_result_screen.dart:91-99` — `Succeeded` ⇒ tiêu đề thành công + nút "Xem lịch học" trỏ tới booking (đang `Expired`); mobile `PaymentPoll` (`payment_poll_controller.dart:92-94`) chỉ invalidate ví/booking.
- Kịch bản: học viên tạo lịch (giữ chỗ 15 phút) → mở trang VNPay/Simulated → để quá 15 phút (job `ExpirePendingBookings` chuyển `Expired`) hoặc buổi đầu tới giờ → bấm thanh toán → IPN `00` → payment `Succeeded`, tiền vào `Available` → trang kết quả báo "Thanh toán thành công", mở lịch thấy "Hết hạn" mà không có lời giải thích; người dùng tưởng mất tiền hoặc tưởng lịch đã được giữ.
- Mức: **Cao** (sai lệch trạng thái booking/payment giữa backend và hai client, liên quan tiền — tuy tiền không mất).
- Sửa: thêm trường vào `PaymentDto` (vd. `outcome: BookingPaid | CreditedToWallet` suy từ `journals.type` theo `payment_id`, hoặc thêm cột `credited_to_wallet` vào `payments` bằng migration) và `bookingStatus`; web/mobile hiển thị "Lịch đã hết hạn trước khi thanh toán xong, {amount} đã được nạp vào ví" + nút "Đặt lại"/"Xem ví". Thêm integration test IPN sau khi lịch hết hạn kiểm `PaymentDto`.

### Trung bình

**M1. Rò hạn mức chat khi người dùng huỷ trong lúc chờ cổng sinh.**
- `backend/src/TutorPlatform.Application/Ai/Chat/SendAssistantMessage.cs:141-151`: `quota.TryReserveChatAsync` rồi `gate.AcquireAsync(userId, cancellationToken)`; `backend/src/TutorPlatform.Infrastructure/Ai/AiConcurrencyGate.cs:45` chờ `WaitAsync(timeout, cancellationToken)` ném `OperationCanceledException` khi client ngắt. Handler không bắt OCE nên không `RefundChatAsync`.
- Kịch bản: máy đang sinh cho người khác (hàng đợi 3), người dùng gửi câu hỏi rồi bấm Dừng/đóng tab trong 10 giây chờ ⇒ `chat` bị trừ 1 mà không có câu hỏi/câu trả lời nào được lưu. Lặp nhiều lần (mạng chập chờn) ⇒ hết hạn mức ngày vô cớ.
- Sửa: bọc `AcquireAsync` trong `try/catch (OperationCanceledException)` ⇒ refund rồi ném lại; hoặc giành cổng trước, giữ hạn mức sau (cổng nhả ngay khi quota 429).

**M2. Hằng số chính sách bị nhân bản cứng ở web và mobile trong khi backend đọc từ cấu hình.**
- `web/src/features/booking/slots.ts:22` (`PAYMENT_HOLD_MS` 15 phút, ghi chú "API chưa trả hạn"), `web/src/features/student/rules.ts:13-15` (vào lớp ±15/30 phút, huỷ 24 giờ); `mobile/lib/features/booking/domain/slot_grid.dart:20`, `mobile/lib/features/bookings/domain/booking_rules.dart:10-12`. Backend: `Payments:PaymentTimeoutMinutes`, `Booking:FreeCancellationHours`, `Payments:DisputeWindowHours`, `Classroom:JoinBefore/AfterMinutes` (`BookingPolicy.cs`, `ClassroomSettings.cs`).
- Kịch bản: đổi `Booking:FreeCancellationHours=12` trên server ⇒ web/mobile vẫn ẩn nút huỷ khi còn 20 giờ (người dùng không huỷ được dù backend cho phép); đổi `PaymentTimeoutMinutes=30` ⇒ đồng hồ đếm ngược hiển thị sai 15 phút.
- Sửa: trả mốc tuyệt đối trong DTO (`paymentExpiresAt`, `cancellableUntil`; `releaseAfter` và classroom `canJoinFrom/Until` đã có) hoặc endpoint `GET /api/config` công khai; client chỉ so sánh mốc, không tính lại chính sách. (Backlog GĐ5 đã ghi `paymentExpiresAt`.)

**M3. Thông báo sau commit tạo một scope + một truy vấn COUNT + một push cho MỖI thông báo (tuần tự).**
- `backend/src/TutorPlatform.Infrastructure/Realtime/NotificationDelivery.cs:24-42` (`UnreadCountChanged` mở `CreateAsyncScope` + `CountAsync` cho từng thông báo), gọi từ `NotificationService.Publish` (`NotificationService.cs:88-95`); `PostCommitActions.FlushAsync` chạy tuần tự (`PostCommitActions.cs:59-71`).
- Kịch bản: job nhắc lịch với lô 100 buổi (`SendSessionRemindersCommand.cs:84-92`) ⇒ 200 thông báo trong một `SaveChanges` ⇒ sau commit mở 200 scope, 200 COUNT, 200 lần gửi `UnreadCountChanged` tuần tự; cùng người nhận nhiều buổi thì gửi trùng số chưa đọc. Không sai dữ liệu nhưng kéo dài job và chiếm pool kết nối.
- Sửa: gom `UnreadCountChanged` theo `userId` trong một lần flush (một scope, một truy vấn `GROUP BY user_id`), hoặc tính đếm ngay trong giao dịch và chỉ đẩy số.

**M4. Nhắc lịch xử lý cả lô trong MỘT `SaveChanges`: xmin lệch ở bất kỳ booking nào ⇒ bỏ cả lô; at-most-once.**
- `backend/src/TutorPlatform.Application/Bookings/Reminders/SendSessionRemindersCommand.cs:84-98` (đánh dấu cả lô rồi lưu, `ConcurrencyConflictException` ⇒ `Skipped`), khác với các job khác (`ExpirePending`, `AutoComplete`, `ReleaseDuePayouts`) đã dùng "mỗi phần tử một giao dịch" qua `JobFailureTracker`.
- Kịch bản: lô 100 booking; trong lúc job gửi email (SMTP chậm), một gia sư chốt buổi của 1 booking trong lô ⇒ lần lưu `ClearReminderSent` lỗi (`:121-129`, cờ giữ, buổi lỗi không được nhắc lại); hoặc đụng ngay lần lưu đầu ⇒ 100 buổi không được nhắc vòng này; nếu gia sư thao tác liên tục, lô có thể bị bỏ nhiều vòng liền (starvation) — chưa xác minh tần suất thực tế.
- Sửa: chuyển sang cùng khung `failures.ProcessAsync` (mỗi buổi một giao dịch, đánh dấu + gửi + lưu), hoặc đánh dấu bằng `UPDATE ... WHERE reminder_sent=false RETURNING` không qua xmin booking.

**M5. Hai cơ chế múi giờ song song.**
- `backend/src/TutorPlatform.Application/Ai/Usage/AiQuota.cs:75-86` (`VietnamOffset = +7` cố định) và `GetAiAdminOverview` dùng offset; phần booking/VNPay/thông báo dùng `TimeZoneInfo` IANA `Asia/Ho_Chi_Minh` (`BookingPolicy.TimeZoneId`, `BookingSettings.TimeZone`).
- Hiện không sai (VN không có giờ mùa hè) nhưng là hai nguồn sự thật; nếu `TimeZoneId` cấu hình được, phần AI sẽ lệch. Sửa: `AiQuotaService` nhận `BookingSettings.TimeZone` (hoặc một `TimeZoneSettings` chung).

### Thấp

| # | Phát hiện | Tệp:dòng | Kịch bản | Sửa |
|---|---|---|---|---|
| L1 | Câu hỏi được lưu và hạn mức bị trừ nhưng không có tin trả lời nào được lưu nếu client ngắt giữa lúc handler trả về và `response.StartAsync`. | `SseResults.cs:48-50`; `SendAssistantMessage.cs:178-181`, `:222-225` | Mạng rớt đúng sau khi POST được xử lý: `StartAsync(abort)` ném, `events == null` ⇒ `RunAsync`/`PersistAsync` không chạy; hội thoại có tin user "mồ côi", `chat` −1. Hiếm. | Trong `finally` của `ExecuteAsync`, nếu `events is null` thì gọi đường "huỷ sớm" (lưu tin Cancelled rỗng + refund) hoặc hoãn lưu tin user tới khi stream bắt đầu. |
| L2 | Thông điệp lỗi huỷ sai ngữ cảnh: lịch `Confirmed` không còn buổi sắp tới, học viên huỷ ⇒ `booking.cancellation_window_passed` ("cần còn ≥ 24 giờ") dù thực chất là "không còn buổi để huỷ"; web `cancelQuote` trả `none` (ẩn nút, không giải thích). | `Booking.cs:329-341`, `:354-360`; `web/src/features/student/rules.ts:114`; `booking_rules.dart:141` | Lịch 1 buổi đã qua giờ, gia sư chưa chốt; học viên gọi API huỷ ⇒ thông báo về 24 giờ gây hiểu nhầm. | Kiểm `upcoming is null` trước cho cả hai bên ⇒ `booking.no_upcoming_sessions`; client hiện lý do thay vì ẩn nút. |
| L3 | Backend không kiểm `Booking.Mode == Online` khi vào phòng học; web/mobile ẩn nút với lịch Offline. | `ClassroomAccess.cs:27-28`, `:44-69`; `rules.ts:74`; `booking_rules.dart:55` | Gọi REST/hub trực tiếp với buổi Offline vẫn vào được phòng (vô hại, nhưng lệch quy tắc giữa lớp). | Thêm `BookingMode` vào `ClassroomSessionInfo` và từ chối `Offline`, hoặc bỏ điều kiện ở client cho nhất quán. |
| L4 | `PostCommitInterceptor.Flush` đồng bộ gọi `FlushAsync().GetAwaiter().GetResult()` (sync-over-async). | `PostCommitInterceptor.cs:141` | Chỉ chạy khi có `SaveChanges`/`Commit` đồng bộ (hiện không thấy trong mã sản phẩm); nếu sau này có, có thể nghẽn thread pool. | Ném `NotSupportedException` ở nhánh đồng bộ hoặc log cảnh báo. |
| L5 | `AiConcurrencyGate.Lease` và `AssistantReply` được nhả ở `RegisterForDispose`, `releaseOnStop` và `catch` của handler — đã kiểm, idempotent, không rò khi endpoint ném. | `AiConcurrencyGate.cs:31-92`; `SseResults.cs:24,41` | — | Không cần sửa (ghi nhận). |
| L6 | Mobile `joinOpensSoon` dùng lại hằng `freeCancelWindow` (24 giờ huỷ) làm ngưỡng "sắp mở lớp". | `booking_rules.dart:65-73` | Đổi chính sách huỷ ⇒ nhãn "Mở lúc HH:mm" đổi theo một cách vô nghĩa. | Tách hằng `joinSoonWindow`. |
| L7 | `BookingSummaryDto` thiếu `nextSessionId`/`nextSessionEndsAt`, `BookingDto` thiếu `paymentExpiresAt` (backlog GĐ5 còn mở) ⇒ client tính lại từ `createdAt` + hằng số (xem M2). | `BookingDtos.cs:27-68`; `slots.ts:21-22` | — | Bổ sung trường vào DTO + `gen:api` + DTO Dart. |
| L8 | `schema.ts` từng được sửa tay (PROGRESS ghi `updatedAt`); không có tệp OpenAPI JSON trong repo để diff trong CI. | `web/package.json` (`gen:api` cần API đang chạy); `web/src/api/generated/schema.ts` | Đã kiểm enum và `BookingDto`/`BookingSessionDto`/`PaymentDto` khớp backend tại thời điểm rà; không đảm bảo cho lần đổi DTO sau. | Xuất `openapi/v1.json` lúc build và thêm bước CI `gen:api` + `git diff --exit-code`. |
| L9 | `ExecuteSqlRawAsync` dùng cho `SET LOCAL hnsw.*` (chuỗi hằng, không tham số) — không vi phạm quy tắc 2 (không ALTER schema) nhưng nên dùng `ExecuteSqlAsync` cho nhất quán. | `PgVectorStores.cs:149-156`; `PgTutorEmbeddings.cs:140-147` | — | Đổi sang `ExecuteSqlAsync`. |

## 5. Đã kiểm, không có vấn đề

- **Ranh giới kiến trúc**: `Domain` không tham chiếu gói nào; `Application` chỉ có FluentValidation, Mediator.Abstractions, `Microsoft.Extensions.AI.Abstractions`, DI/Logging abstractions (`TutorPlatform.Application.csproj:3-15`); EF/ASP.NET/Npgsql chỉ ở Infrastructure/Api; có `ArchitectureTests.cs`. Endpoint chỉ nhận request → `ISender.Send` → `ToHttpResult()` (`BookingEndpoints`, `PaymentEndpoints`, hub). Lỗi → ProblemDetails có `code` + `Retry-After` (`ResultExtensions.cs:37-59`); phân trang `PagedResult<T>` + `PageRequest`.
- **Đặt lịch trùng**: advisory lock theo gia sư và học viên (`BookingRepository.LockSchedulesAsync`) → kiểm giới hạn chờ → kiểm chồng giờ → `SaveChanges` bắt `23P01` (exclusion) và `40P01/40001` (`CreateBookingCommand.cs:129-162`, `AppDbContext.cs:170-198`). `CreatePayment` khoá cùng khoá. Mọi sửa buổi học đều đánh dấu booking cha Modified để UPDATE kèm xmin (`AppDbContext.TouchModifiedBookings`), nên huỷ / chốt buổi / giải ngân / khiếu nại / hết hạn / trả ví song song đều loại trừ lẫn nhau bằng 409.
- **Sổ cái**: `LedgerService.PostAsync` bắt buộc trong giao dịch, tạo tài khoản lười trên kết nối riêng tự commit, khoá `ORDER BY id FOR NO KEY UPDATE`, `Journal.Create` kiểm cân bằng và số dư âm, CHECK ở CSDL; thứ tự khoá payment → booking → tài khoản nhất quán ở IPN, ví, hoàn tiền, giải ngân, rút tiền. Không có đường nào trừ tiền hai lần: IPN khoá dòng payment (`GetByTxnRefForUpdateAsync`) và trả `02` khi không còn `Pending`; `ReleaseDuePayouts` đọc lại và `Release` kiểm `ReleasePending`; `WithdrawalTransitions` khoá dòng yêu cầu + unique một phần `Requested`.
- **IPN VNPay**: thứ tự 97 → 01 → 04 → 02 đúng mẫu; chặn phát lại query URL thanh toán (`RequestOnlyKeys`); so `vnp_TmnCode`; `vnp_Amount` ×100 và `decimal` không `double`; `vnp_CreateDate/ExpireDate` theo `Asia/Ho_Chi_Minh`; return URL chỉ redirect, client poll `GET /api/payments/{txnRef}` và không tin `status` trên URL (web + mobile).
- **Hết hạn/hoàn tiền**: `IsExpiredAt` nhất quán giữa `PendingLimitErrorAsync`, `GetExpiredUnconfirmedIdsAsync`, `PayWithWallet`, `CreatePayment`; `Expire`/`Reject`/`Cancel` trả tổng tiền `Held` của buổi bị huỷ; `MarkPaid` ném khi buổi đầu đã tới giờ ⇒ IPN chuyển tiền vào ví (đúng về tiền, xem C1 về hiển thị).
- **Phát sau commit**: `PostCommitActions` gắn với DbContext, flush ở `TransactionCommitted`/`SavedChanges` ngoài giao dịch, discard ở rollback/lỗi; `EfUnitOfWork` dọn ChangeTracker + queue khi thất bại; hub chỉ là cổng vào (`ChatHub`, `ClassroomHub`), kiểm quyền ở handler, nhóm SignalR chỉ thêm sau khi handler cho phép.
- **AI**: thứ tự kiểm (hợp lệ → chủ → đầy → kiểm duyệt → sẵn sàng → hạn mức → cổng) đúng `ai-contract.md` mục 3.1; hạn mức bằng upsert nguyên tử (`AiUsageStore`); lease nhả idempotent cả khi client ngắt (`releaseOnStop`) và khi response dispose; tin dở lưu `Cancelled` bằng token riêng 5 giây; hoàn hạn mức chỉ khi `Failed`/`TimedOut` chưa có token. SSE định dạng `id/event/data` + `: ping`; bộ đọc web (`SseParser`, xử lý `\r\n` cắt mảnh, UTF-8 stream) và mobile (`LineSplitter` + `utf8.decoder`) đúng đặc tả; cả hai thử lại một lần khi 409 `ai.generation_in_progress` sau Dừng, coi luồng đóng không có sự kiện kết thúc là `ai.unavailable`.
- **Auth client**: web refresh single-flight + `navigator.locks` + BroadcastChannel, chỉ 400/401/403 mới xoá phiên, 408/429 tôn trọng `Retry-After`; mobile `TokenRefresher` single-flight + epoch chống phiên sống lại, `AuthInterceptor` thử lại đúng một lần và clone `FormData`. `hubManager` web/mobile cùng chính sách retry, phát hiện "rớt nhanh" (vượt trần kết nối), `accessTokenFactory` lấy token mới mỗi lần bắt tay.
- **Hợp đồng giữa lớp**: `BookingStatus`, `SessionStatus`, `PayoutStatus`, `PaymentStatus`, `NotificationType`, `AiMessageStatus`, `DocumentStatus`, `StudyItemKind` khớp backend / `schema.ts` / Dart (Dart có `unknown` dự phòng). `BookingDto`/`BookingSessionDto`/`PaymentDto` khớp. Tiền: backend `decimal`, web `toMoney` (schema `number | string`), mobile `MoneyConverter`/`parseVnd` → `int` VND. `SessionAmount` làm tròn AwayFromZero; web `Math.round` và Dart `.round()` cho cùng kết quả với số dương; tổng = tổng từng buổi ở cả ba lớp. Lưới tuần web/mobile cùng quy tắc với `TutorProfile.IsAvailable` (một ngày, nằm trọn trong khung; backend còn gộp khung liền kề — client chỉ "chặt hơn", không mở sai). Giờ: lưu UTC, client đổi qua UTC+7 cố định (`fromVnLocal`/`toVn`), backend `TimeZoneInfo` — cùng kết quả với VN.
- **Thông báo/chat ở web**: upsert theo `updatedAt` đúng hợp đồng realtime; tin chat sắp lại theo `(sentAt, id)`; tải lại khi mở lại hội thoại và sau mỗi lần nối lại hub.
- **Migrations**: 18 migration, snapshot có `embedding_claimed_until` (migration mới nhất `Phase8DocumentUniqueSha`); không có `ExecuteSqlRaw` đổi schema lúc khởi động (chỉ `SET LOCAL`, L9). Không chạy `dotnet ef migrations has-pending-model-changes` trong lần này (chưa xác minh snapshot khớp model 100%).

## 6. Khuyến nghị kiến trúc

1. **Một nguồn sự thật cho chính sách** (M2/L7): DTO trả mốc tuyệt đối; client không tính lại chính sách. Thêm kiểm tra tự động cấm hằng số chính sách ở client, hoặc endpoint cấu hình công khai.
2. **Kết quả nghiệp vụ của thanh toán tách khỏi trạng thái kỹ thuật** (C1): `PaymentStatus` giữ nguyên (cổng), thêm `outcome` nghiệp vụ; client hiển thị theo `outcome`.
3. **Thống nhất khung job nền**: đưa nhắc lịch về "mỗi phần tử một giao dịch" như ba job còn lại (M4); gom việc sau commit theo người nhận (M3).
4. **Hợp đồng API kiểm trong CI** (L8): xuất OpenAPI lúc build, sinh `schema.ts` và DTO Dart từ cùng tệp, `diff --exit-code`.
5. **Múi giờ một chỗ** (M5): một `TimeZoneSettings` dùng chung cho booking, VNPay, AI quota, admin overview.
6. Backlog đã ghi ở PROGRESS vẫn đúng và nên giữ: Redis backplane cho presence/phòng học/cổng AI khi >1 instance; `paymentExpiresAt`.

## 7. Giới hạn của lần rà

- Không chạy test/Docker; không đọc toàn bộ `Documents.cs` (677 dòng), `WhiteboardStore.cs`, `StudyItems.cs`, `IdentityService.cs`, các trang web/mobile lớn (`BookingWizardPage`, `room_view.dart`) — chỉ đọc phần liên quan luồng tiền/lịch/SSE/auth.
- Chưa kiểm `has-pending-model-changes`, chưa đối chiếu từng DTO AI (quiz/flashcard) giữa `schema.ts` và Dart (chỉ đối chiếu enum và DTO booking/payment/notification).


---

# Rà soát bảo mật toàn hệ thống — lần hai

Ngày: 2026-11-13. Nhánh `chat-luong-ra-soat-toan-he-thong` (HEAD `f3828f2`). Người thực hiện: subagent `security-auditor`, chỉ đọc mã, không sửa mã sản phẩm. Lần một: `docs/security-audit-phase-8.md` (0 Nghiêm trọng / 0 Cao / 2 Trung bình / 13 Thấp) — các mục đó KHÔNG lặp lại dưới đây trừ khi có bằng chứng mới.

## 1. Phạm vi và phương pháp

- Liệt kê toàn bộ 97 route từ `backend/src/TutorPlatform.Api/Endpoints/*.cs` + 3 hub SignalR, đối chiếu từng route với policy ở endpoint và kiểm sở hữu ở handler (bảng ở mục 3).
- Đọc trực tiếp: xác thực (`JwtTokenService`, `IdentityService`, `GoogleLoginCommand`, `RefreshToken/Logout/ResetPassword/ConfirmEmail`), thanh toán (`HandlePaymentIpnCommand`, `VnPayProtocolGateway`, `VnPaySigner`, `SimulatedPaymentGateway`, `CreatePayment`, `PayWithWallet`), sổ cái (`LedgerService`, `EscrowLedger`, `WithdrawalCommands`, `DisputeCommands`, `ReleaseDuePayoutsCommand`), realtime (`ChatHub`, `ClassroomHub`, `PresenceHub`, `ClassroomRoomCommands`, `ClassroomAccess`), tệp (`LocalFileStorage`, `FileResultExtensions`, `DocumentSignature`/`ZipBombGuard`, `TextExtractors`, `Attachments`), AI (`DocumentAccess`, `RagService`, `PgVectorRetriever`, `PromptBuilder`, `RagText`, `SessionSourceCollector`, `RecommendTutors`, `TutorEmbeddingText`, `StudyItems`, `AiConversations`), hạ tầng API (`Program.cs`, `RateLimiting`, `SecurityHeaders`, `ApiServiceCollectionExtensions`, `GlobalExceptionHandler`, `ForwardedHeadersSetup`, `appsettings.json`), web (`authStore.ts`, `CertificatesPage.tsx`, grep XSS/URL), mobile (`token_store.dart`, `api_client.dart`, `env.dart`, `payment_url_guard.dart`, `AndroidManifest.xml`), CI (`ci.yml`, `deploy.yml`, `release-apk.yml`), `infra/docker-compose.yml`.
- Chưa dựng API trong Docker để khai thác thật (hết ngân sách thời gian); mọi phát hiện dưới đây là từ đọc mã, mức độ ghi rõ "đã xác minh bằng mã" hoặc "chưa xác minh".

## 2. Tổng hợp

| Mức | Số lượng |
|---|---|
| Nghiêm trọng | 0 |
| Cao | 0 |
| Trung bình | 1 (rủi ro thiết kế đã chấp nhận trong ADR, ghi lại vì lần một không nêu) |
| Thấp | 9 |
| Ghi chú/khuyến nghị | 6 |

Kết luận: không tìm thấy IDOR/BOLA, leo thang quyền, mass assignment hay race tài chính nào có thể khai thác. Mô hình "kiểm sở hữu trong handler, trả 404 thay vì 403" được áp dụng nhất quán trên mọi route có id tài nguyên.

## 3. Bảng đối chiếu route - policy - kiểm sở hữu

Ký hiệu: Policy = `RequireAuthorization(...)` ở endpoint (fallback policy bắt đăng nhập cho mọi route không `AllowAnonymous`, `AuthServiceCollectionExtensions.cs:85`); Sở hữu = nơi handler lọc theo người gọi.

| Nhóm / route | Policy | Kiểm sở hữu / ghi chú |
|---|---|---|
| `POST /api/auth/register, confirm-email, resend-confirmation, login, google, refresh, forgot-password, reset-password` | Anonymous + rate limit Auth/Refresh theo IP | Không có tài nguyên theo id; `reset-password` thu hồi mọi refresh token cùng giao dịch (`ResetPasswordCommand.cs:45-61`) |
| `POST /api/auth/logout` | Authenticated | Chỉ thu hồi chuỗi token thuộc `userId` hiện tại (`JwtTokenService.cs:248-252`), không huỷ phiên người khác |
| `GET /api/users/me` | Authenticated | Từ claim |
| `GET /api/catalog/*` | Anonymous | Danh mục công khai |
| `GET /api/tutors`, `/{id}`, `/{id}/reviews`, `/{id}/busy` | Anonymous + Public rate limit | Chỉ hồ sơ Approved; không email/userId; tên học viên che |
| `GET/PUT /api/tutors/me/profile, subjects, availability`; `POST/DELETE/GET /certificates` | Tutor | Hồ sơ theo `userId` claim, không nhận id từ client; `UpsertMyTutorProfileCommand` chỉ có 6 trường nghiệp vụ, trạng thái duyệt không bind được (`MyTutorProfile.cs:48-55`) nên không mass assignment; bằng cấp lọc `TutorProfileId` của mình |
| `POST /api/bookings` | Student + rate limit | Giá lấy từ hồ sơ gia sư, không nhận từ client (`CreateBookingCommand.cs:24-32,107-118`); chặn tự đặt (`Booking.cs:119-121`); advisory lock + exclusion constraint |
| `GET /api/bookings` | Authenticated | Lọc `StudentId == userId` hoặc `TutorProfileId` của mình (`BookingQueries.cs:117-138`) |
| `GET /api/bookings/{id}` | Authenticated | Học viên/gia sư của booking hoặc Admin (`BookingQueries.cs:51-52`) |
| `POST /api/bookings/{id}/confirm, reject`, `sessions/{sid}/complete, no-show` | Tutor | Handler kiểm gia sư của booking (mẫu chung nhóm Actions, test tích hợp GĐ2) |
| `POST /api/bookings/{id}/cancel` | Authenticated | Học viên hoặc gia sư của booking, khác thì 404 |
| `POST /api/bookings/{id}/review` | Student | `booking.StudentId != userId` -> 404 (`CreateReviewCommand.cs:90`) |
| `POST /api/bookings/{id}/payments`, `pay-with-wallet` | Student + rate limit | `booking.StudentId != userId` -> 404 (`CreatePaymentCommand.cs:72`, `PayWithWalletCommand.cs:93`) |
| `POST /api/bookings/{id}/sessions/{sid}/dispute` | Student + rate limit | `booking.StudentId != userId` -> 404 (`DisputeCommands.cs:103`) |
| `GET /api/payments/vnpay/ipn`, `/vnpay/return` | Anonymous + PaymentCallback rate limit | Chữ ký HMAC-SHA512 so sánh thời gian hằng (`VnPaySigner.cs:71-85`); chặn phát lại query URL thanh toán làm IPN (`VnPayGateway.cs:101-117`); khoá dòng payment `FOR NO KEY UPDATE`, số tiền khớp, chỉ chốt từ Pending (`HandlePaymentIpnCommand.cs:123-138`) |
| `GET /api/payments/{txnRef}` | Authenticated | `p.UserId == userId` (`GetPaymentQuery.cs:31`) |
| `GET/POST /api/payments/simulator` | Anonymous, chỉ map khi Simulated + Dev/Testing hoặc cờ rõ | Chỉ chấp nhận đơn ký đúng khoá giả lập; đi qua cùng handler IPN |
| `GET /api/wallet`, `/transactions` | WalletUser | Theo `userId` claim |
| `POST /api/withdrawals`, `GET`, `POST /{id}/cancel` | WalletUser (+ rate limit tạo) | `ownerId` so khớp trong `WithdrawalTransitions.RunAsync` (`WithdrawalCommands.cs:434-438`); unique partial index chống 2 yêu cầu chờ |
| `GET/POST /api/admin/withdrawals*` | Admin | `PayoutsBlocked` chặn duyệt khi tiền giả lập (`WithdrawalCommands.cs:286-290`) |
| `GET /api/admin/disputes`, `POST /{id}/resolve` | Admin | Xmin booking + dispute |
| `GET /api/admin/payments`, `/finance/summary`, `/finance/integrity` | Admin | Chỉ đọc |
| `GET /api/admin/users`, `POST /{id}/lock, unlock` | Admin | Không tự khoá, không khoá Admin khác; thu hồi refresh token cùng giao dịch (`SetUserLockCommand.cs:46-77`) |
| `GET /api/admin/tutors*`, `POST approve/reject`, `GET /{id}/certificates/{certId}/file` | Admin | certId phải thuộc profile id (`Certificates.cs:325`) |
| `GET /api/admin/ai/overview` | Admin | Chỉ số liệu tổng hợp |
| `GET/POST /api/conversations`, `GET/POST /{id}/messages`, `POST /{id}/read`, `POST/GET /{id}/attachments/{aid}` | ChatUser (+ rate limit) | `IsParticipant(userId)` ở mọi handler; đính kèm phải cùng hội thoại và do chính người gửi tải (`Conversation.cs:106`), chưa gắn tin thì chỉ người tải xem (`Attachments.cs:233-237`); gia sư chỉ mở chat với học viên đã trả tiền (`Conversations.cs:76-88`) |
| `GET /api/notifications*`, `POST /{id}/read`, `/read-all` | Authenticated | Theo `userId` (404 nếu của người khác) |
| `GET /api/classroom/sessions/{sid}` | Authenticated | Join `b.StudentId == userId` hoặc `t.UserId == userId` (`ClassroomAccess.cs:55`) |
| `/api/ai/status`, `conversations*` | AiUser | `OwnerId == userId`; tạo kèm bookingId kiểm thành viên (`AiConversations.cs:86-100`); Admin không đọc |
| `/api/ai/documents*` | AiUser | `DocumentAccess.Readable/Deletable` lọc trong SQL (`DocumentAccess.cs:13-47`); upload với bookingId kiểm `IsActiveBookingMemberAsync` (`Documents.cs:77-84`); chunk phải thuộc document (`Documents.cs:544`) |
| `/api/ai/quizzes, flashcards, summaries, study-plans` | AiUser + rate limit | Nguồn gom qua `SessionSourceCollector` lọc quyền trong SQL, booking không phải của mình -> 404 (`SessionSourceCollector.cs:82-99`) |
| `/api/ai/tutor-recommendations` | Student + rate limit | Chỉ hồ sơ Approved, không PII trong embedding (`TutorEmbeddingText.cs:7-18`) |
| `/api/ai/study-items*` | AiUser | `StudyAccess.Visible/Owned`; chia sẻ chỉ người tạo đồng thời là gia sư của buổi (`StudyItems.cs:208-231`) |
| `/api/ai/transcriptions` | AiUser + rate limit | Không lưu âm thanh; giới hạn 2,5 MB |
| Hub `/hubs/chat` | ChatUser | Cùng Command với REST; `BindCaller` gắn `Context.User` vào scope (`ChatHub.cs:78-79`) |
| Hub `/hubs/notifications` | Authenticated | Chỉ nhận sự kiện theo `UserIdentifier` = claim `sub` |
| Hub `/hubs/classroom` | Authenticated | `JoinSession` kiểm thành viên TRƯỚC khi `AddToGroupAsync` (`ClassroomHub.cs:36-38`); mọi lệnh sau đọc phòng theo `ConnectionId` server cấp, `sessionId` client gửi chỉ phải khớp (`ClassroomRoomCommands.cs:39-45`); `SendSignal` chỉ tới kết nối của đối phương trong phòng (`ClassroomRoomCommands.cs:565`) |

Mass assignment: mọi Command nhận từ body là `record` với tập trường cố định; không có entity nào bind thẳng từ request; enum kiểm `IsInEnum`.

## 4. Phát hiện

### Nghiêm trọng
Không có.

### Cao
Không có.

### Trung bình

**M1. Web lưu refresh token 7 ngày trong `localStorage["tp.rt"]`: một lỗi XSS bất kỳ trên web sẽ thành chiếm phiên bền (không chỉ 15 phút).** (đã xác minh bằng mã; rủi ro thiết kế đã chấp nhận ở ADR 0002/0010, lần một không nêu)
- Tệp: `web/src/features/auth/authStore.ts:11,23,79-88`; `web/CLAUDE.md` (refresh token trong localStorage).
- Kịch bản: kẻ tấn công chèn được script (XSS qua thư viện bên thứ ba, extension độc, supply-chain npm) -> đọc `localStorage.tp.rt` -> gọi `POST /api/auth/refresh` từ máy khác -> nhận cặp token mới; chuỗi xoay vòng chỉ phát hiện khi nạn nhân dùng lại token cũ sau ân hạn 30 s (`JwtTokenService.cs:131-140`), lúc đó kẻ tấn công đã có token mới hợp lệ. Giảm nhẹ hiện có: CSP `script-src self` không `unsafe-inline` trên Pages; markdown/linkify tự dựng, grep toàn `web/src` không có `innerHTML`/`dangerouslySetInnerHTML`; reuse detection.
- Sửa (khi có thời gian): chuyển refresh token sang cookie `HttpOnly; Secure; SameSite=Strict` chỉ gửi tới `/api/auth/refresh` và `/api/auth/logout` cho web, giữ body cho mobile; hoặc ít nhất rút `RefreshTokenDays` cho web xuống 1 ngày. Nếu không đổi, ghi rõ trong báo cáo là rủi ro đã chấp nhận.

### Thấp

| # | Phát hiện | Tệp:dòng | Cách sửa |
|---|---|---|---|
| L1 | Access token vẫn dùng được tới 15 phút sau khi admin khoá tài khoản hoặc người dùng đặt lại mật khẩu (JWT không trạng thái, đã ghi trong chú thích). Trong 15 phút đó tài khoản bị khoá vẫn gửi chat, vẽ bảng, gọi AI. | `SetUserLockCommand.cs:13-15`, `ResetPasswordCommand.cs:14-15`, `AuthServiceCollectionExtensions.cs:136-158` | Thêm claim security stamp rút gọn vào access token và kiểm trong `OnTokenValidated` bằng cache 1 phút; hoặc danh sách đen `jti` trong bộ nhớ cho tài khoản vừa khoá. |
| L2 | `ReadHubAccessTokenFromQuery` nhận token qua query cho mọi đường dẫn `/hubs` khi không có header. Bổ sung cho L10 lần một: SignalR JS và `signalr_netcore` đều gửi `access_token` ở cả request `negotiate` (HTTP POST thường), nên nếu Render/Cloudflare ghi query thì lộ ở mỗi lần kết nối, không chỉ WebSocket. Chưa xác minh log của edge. | `AuthServiceCollectionExtensions.cs:166-183`; `mobile/lib/core/realtime/signalr_hub_connection.dart:15-19` | Client gửi header cho negotiate (`HttpConnectionOptions.headers`), server chỉ nhận query khi là upgrade WebSocket/SSE; hoặc vé hub ngắn hạn dùng một lần. |
| L3 | `window.open` tab trống rồi gán `location = blob:` để xem bằng cấp: tệp mở dưới origin của web app, mất `CSP: sandbox` và `Content-Disposition` của API. Hiện chỉ PDF/JPEG/PNG (magic bytes) nên không có DOM XSS; nếu sau này cho phép SVG/HTML sẽ thành XSS stored (chủ hồ sơ tự xem là self-XSS, admin xem là XSS thật). | `web/src/features/tutor-dashboard/pages/CertificatesPage.tsx:49-56`; `backend/src/TutorPlatform.Application/Common/Files/FileSignature.cs` | Giữ allowlist; thêm test khẳng định SVG bị từ chối; cân nhắc iframe `sandbox` trong trang thay vì tab mới. |
| L4 | Rate limiter, presence tracker, `ClassroomRateLimiter`, `ChatMessageRateLimiter`, `IWhiteboardStore`, `AiConcurrencyGate` đều trong bộ nhớ tiến trình: chạy nhiều instance thì hạn mức nhân theo số instance và phòng học tách đôi. | `RateLimiting.cs:554-596`, `Application/Chat/ChatMessageRateLimiter.cs`, `Application/Classroom/ClassroomRateLimiter.cs`, `Infrastructure/Ai/AiConcurrencyGate.cs` | Ghi rõ single instance trong ADR 0015/`render.yaml`; khi scale cần Redis backplane + distributed rate limit. |
| L5 | `POST /api/tutors/me/certificates`, `PUT /api/tutors/me/profile`, `PUT /availability`, `POST /api/bookings/{id}/cancel` (và confirm/reject), `DELETE /api/ai/*` không có rate limit riêng (không có policy toàn cục). Upload bằng cấp bị trần 10 tệp, nhưng tải lên rồi xoá lặp vẫn gây I/O đĩa. | `TutorMeEndpoints.cs:112-150`, `BookingEndpoints.cs:98-180` | Thêm policy write-per-user mặc định (vd. 60/phút) cho mọi POST/PUT/DELETE đã xác thực. |
| L6 | Bộ lọc `IsJailbreakAttempt`/`IsSuspicious` chỉ dựa trên mẫu không dấu; chỉ thị tiếng Anh dạng khác hoặc chèn ký tự zero-width không bị đánh dấu `canh_bao`. Hàng rào chính (tài liệu là dữ liệu trong thẻ, escape `<`, không tool, lọc quyền) vẫn đứng, nên hậu quả chỉ là câu trả lời sai lệch; nhưng tài liệu gắn booking do gia sư tải sẽ ảnh hưởng học viên của buổi đó. | `RagText.cs:203-265`; `DocumentAccess.cs:13-32` | NFKC + bỏ ký tự định dạng Unicode trong `TextFolding.Fold`; ghi vào `docs/ai-contract.md` là kiểm duyệt heuristics. |
| L7 | `GET /api/tutors/{id}/busy` công khai trả mọi khoảng bận của gia sư trong 31 ngày; quan sát theo thời gian suy ra lịch học của học viên (thời điểm, độ dài; không danh tính). | `TutorPublicEndpoints.cs:106-125` | Chấp nhận (cần cho chọn giờ) hoặc yêu cầu đăng nhập Student. |
| L8 | `POST /api/payments/simulator` đổi trạng thái tiền chỉ cần URL đã ký, không cần đăng nhập. Dev/Testing là chủ ý; khi bật `AllowInNonDevelopment` ở demo, ai có URL (ảnh màn hình) đều "thanh toán" thay chủ lịch; hậu quả chỉ là tiền giả vào escrow của chính học viên đó. | `PaymentSimulatorEndpoints.cs:44-86` | Khi bật ở demo: yêu cầu Bearer của chính `payment.UserId` cho POST, hoặc ghi rõ hạn chế. |
| L9 | Bổ sung bằng chứng cho L3/L4 lần một (`AllowedHosts: "*"`, không HSTS): `PaymentRedirects.ToWebUrl` và email đều dựng URL từ `App:WebBaseUrl`, không từ header `Host`, nên không có host-header injection; `EmailTemplates` HtmlEncode mọi giá trị chèn. Giữ mức Thấp. | `PaymentRedirects.cs:25-39`, `EmailTemplates.cs:119` | Như lần một. |

### Ghi chú / khuyến nghị (không tính là lỗ hổng)

1. Race tài chính: đã rà `LedgerService.PostAsync` (khoá tài khoản `ORDER BY id FOR NO KEY UPDATE`, kiểm số dư sau khoá, CHECK không âm ở DB), `WithdrawalTransitions` (khoá dòng yêu cầu rồi mới ghi sổ), `ReleaseDuePayoutsCommand` (xmin booking, mỗi buổi một giao dịch), `HandlePaymentIpn` (khoá payment, thứ tự khoá payment -> booking -> tài khoản), `PayWithWallet` (xmin booking trước khi khoá tài khoản). Không tìm thấy đường trả đôi/rút đôi. Khuyến nghị bảo đảm có integration test 2 IPN song song và 2 withdrawal song song.
2. Refresh token: xoay vòng có điều kiện `revoked_at IS NULL` trong giao dịch, reuse detection theo family với ân hạn 30 s, thu hồi khi tài khoản khoá/chưa xác nhận email (`RefreshTokenCommand.cs:41-48`). Google login: kiểm `aud` bắt buộc (`GoogleTokenVerifier.cs:40-53`), liên kết theo email đã xác minh và xoá mật khẩu chưa chứng minh (chống pre-account takeover). Đạt.
3. Upload: magic bytes cho mọi loại; DOCX qua `ZipBombGuard` (500 mục, 50 MB, tỉ lệ 100) và từ chối macro/embeddings/activeX; PDF mã hoá bị từ chối; trích xuất có timeout và trần trang/ký tự; khoá tệp `{category}/{32 hex}.{ext}` kiểm regex + `GetFullPath` trong gốc. Không SSRF (không tải URL từ người dùng; `IntroVideoUrl` chỉ lưu, allowlist YouTube/Vimeo https). Đạt.
4. RAG / rò rỉ chéo: tập tài liệu được phép tính trong SQL trước khi tìm vector (`RagService.cs:36-73`, `PgVectorRetriever.cs:157-159`); gợi ý gia sư chỉ dùng dữ liệu công khai đã che PII; `SessionSourceCollector` không đọc chat. Đạt.
5. Log: không log token, chữ ký, số tài khoản, nội dung tin; `Microsoft.AspNetCore` ở Warning; mobile `LogInterceptor` tắt header/body và chỉ ở debug. Đạt.
6. CI/CD, mobile, hạ tầng: như lần một (workflow ghim SHA, `persist-credentials: false`, keystore ngoài repo và xoá sau; `allowBackup=false`; release bắt buộc https; WebView allowlist host VNPay/API và không tin `status` trên URL; compose bind `127.0.0.1`). L5 lần một đã được sửa: `release-apk.yml:72` có `--obfuscate --split-debug-info`.

## 5. Giới hạn của lần rà soát

- Không dựng môi trường Docker để khai thác thật; không chạy DAST. Mọi kết luận "đạt" là từ đọc mã và test hiện có trong repo.
- Không đọc `.env` thật, không in bí mật.
- Các handler trong `Bookings/Actions` (confirm/reject/complete/no-show) chưa đọc từng dòng lần này; dựa trên mẫu chung của nhóm và test tích hợp GĐ2.

---

# Backlog sau rà soát

Chưa sửa trong đợt này (không có Nghiêm trọng; Cao duy nhất C1 đã sửa). Nội dung lấy nguyên từ hai báo cáo ở trên; chi tiết tệp:dòng và cách sửa xem mục tương ứng.

## Trạng thái xử lý phía backend (2026-11-15, PR "xử lý backlog backend, phần A")

Các mục dưới đây đã xử lý ở backend. Web đã dùng các trường mới ở lượt 4 (`docs/ui-upgrade-web.md`); mobile chưa.

| Mục | Trạng thái | Ghi chú |
|---|---|---|
| M2, L7 (mã) | Đã làm (backend) | `BookingDto` thêm `paymentExpiresAt`, `cancellableUntil`; `BookingSummaryDto` thêm `nextSessionId`, `nextSessionEndsAt`, `paymentExpiresAt`, `cancellableUntil`; thêm `GET /api/config` công khai (`paymentTimeoutMinutes`, `freeCancellationHours`, `disputeWindowHours`, `classroomJoinBeforeMinutes`, `classroomJoinAfterMinutes`, `timeZone`). Còn việc: web/mobile bỏ hằng cứng, dùng các mốc này. |
| M3 | Đã làm | `NotificationDelivery.UnreadCountChanged` gom theo người nhận: một scope, một truy vấn `GROUP BY`, mỗi người một lần đẩy. |
| M4 | Đã làm | Nhắc lịch: mỗi buổi một giao dịch (`IUnitOfWork` + `JobFailureTracker`); xung đột `xmin` chỉ bỏ buổi đó. |
| M5 | Đã làm | `AiQuotaService` dùng `BookingSettings.TimeZone` (một nguồn múi giờ), bỏ `VietnamOffset` cố định; đúng cả khi múi giờ có giờ mùa hè. |
| L1 (mã) | Không làm | Sửa đúng cần lưu tin user sau khi stream bắt đầu hoặc hoàn tiền trong `finally` của `SseResults`; chạm đường SSE đang ổn định, hiếm gặp, mức Thấp; để sau khi có số liệu thực. |
| L2 (mã) | Đã làm | Lịch `Confirmed` không còn buổi sắp tới: học viên huỷ nhận `booking.no_upcoming_sessions`. Web/mobile vẫn ẩn nút (chưa hiện lý do). |
| L3 (mã) | Đã làm | `ClassroomSessionInfo.IsAvailable` và bộ nhớ đệm khả dụng từ chối lịch `Offline`. |
| L4 (mã) | Đã làm (giảm nhẹ) | Nhánh đồng bộ của `PostCommitInterceptor` ghi cảnh báo và chạy trên thread pool (không treo vì `SynchronizationContext`); chưa cấm hẳn. |
| L6 (mã, mobile) | Không làm | Việc của mobile. |
| L8 (mã) | Một phần | Danh sách operation OpenAPI đã có test khoá (`OpenApiSecurityTests.Document_ListsExactlyTheKnownOperations`); chưa đưa JSON OpenAPI vào repo để diff trong CI. |
| L9 (mã) | Đã làm | `SET LOCAL hnsw.*` dùng `ExecuteSqlAsync`. |
| Bảo mật L1 | Đã làm | Access token mang claim `sst` (HMAC-SHA256 của security stamp, khoá ký JWT, 16 byte) và `OnTokenValidated` kiểm bằng bộ nhớ đệm ≤ 60 giây (`Jwt:RevocationCacheSeconds`, mặc định 30): khoá / đặt lại mật khẩu xoá đệm ngay trên instance xử lý (sau commit) nên request kế tiếp 401, instance khác chậm tối đa bằng thời gian đệm; SignalR dùng chung scheme nên từ chối lúc kết nối (kết nối đang mở không bị cắt). Token cũ chưa có claim vẫn hợp lệ tới hết 15 phút. Không thêm truy vấn mỗi request (có test đếm). Chi tiết: ADR 0017. |
| Bảo mật L2 | Đã làm | Token trong query bị bỏ qua ở `/hubs/*/negotiate` (client SignalR gửi header `Authorization`); chỉ còn dùng cho WebSocket/SSE. Chưa thử tay với app Flutter thật. |
| Bảo mật L5 | Đã làm | Policy `write` (mục `RateLimiting:Write`, 60/phút theo người dùng) cho hồ sơ/lịch rảnh/bằng cấp gia sư, xác nhận/từ chối/huỷ/chốt buổi/đánh giá, xoá hội thoại và tài liệu AI. |
| Bảo mật L6 | Đã làm | `TextFolding.Fold` dùng NFKD (chữ toàn rộng) và bỏ mọi ký tự định dạng Unicode (Cf), kèm test. |
| Bảo mật M1 | Đã làm dạng opt-in (mặc định TẮT) | `Auth:RefreshCookie:Enabled=true` + client gửi `X-Client: web` thì refresh token đi qua cookie `HttpOnly` thay vì body; mobile/không header giữ body. Chưa bật ở bản demo vì web (Cloudflare Pages) và API (onrender.com) khác site (cần `SameSite=None`, bị chặn cookie bên thứ ba) — nên có domain tuỳ chỉnh cùng site trước. Web chưa sửa để dùng cookie. Chi tiết: ADR 0017. |
| Bảo mật L4 | Không làm | Đa instance cần Redis hoặc backplane — ngoài phạm vi miễn phí; giữ một instance theo ADR 0015/`render.yaml`. |
| Bảo mật L3, L7, L8 | Không làm | L3 chỉ cần giữ allowlist; L7 là chấp nhận hoặc yêu cầu đăng nhập (quyết định sản phẩm); L8 chỉ bật ở Dev/Testing. |

## Mã và kiến trúc

Trung bình:
- **M2** Hằng số chính sách (giữ chỗ 15 phút, huỷ miễn phí 24 giờ, vào lớp ±15/30 phút) bị nhân bản cứng ở web và mobile trong khi backend đọc từ cấu hình. Hướng sửa: DTO trả mốc tuyệt đối (`paymentExpiresAt`, `cancellableUntil`) hoặc `GET /api/config`.
- **M3** Thông báo sau commit mở một scope, một COUNT và một push cho mỗi thông báo, tuần tự (`NotificationDelivery.cs`, `PostCommitActions.cs`). Hướng sửa: gom theo `userId` trong một lần flush.
- **M4** Nhắc lịch xử lý cả lô trong một `SaveChanges`; xmin lệch ở một booking thì bỏ cả lô (`SendSessionRemindersCommand.cs`). Hướng sửa: mỗi buổi một giao dịch qua `JobFailureTracker`.
- **M5** Hai cơ chế múi giờ song song (offset +7 cố định ở AI quota, `TimeZoneInfo` ở booking). Hướng sửa: một `TimeZoneSettings` dùng chung.

Thấp:
- **L1** Client ngắt giữa lúc handler trả về và `response.StartAsync`: tin user mồ côi, hạn mức chat bị trừ.
- **L2** Thông điệp huỷ sai ngữ cảnh khi lịch `Confirmed` không còn buổi sắp tới.
- **L3** Backend không kiểm `Booking.Mode == Online` khi vào phòng học (client có ẩn nút).
- **L4** `PostCommitInterceptor.Flush` đồng bộ dùng sync-over-async.
- **L6** Mobile `joinOpensSoon` dùng lại hằng `freeCancelWindow`.
- **L7** `BookingSummaryDto` thiếu `nextSessionId`/`nextSessionEndsAt`, `BookingDto` thiếu `paymentExpiresAt`.
- **L8** Không có OpenAPI JSON trong repo để diff trong CI; `schema.ts` từng sửa tay.
- **L9** `ExecuteSqlRawAsync` cho `SET LOCAL hnsw.*` nên đổi sang `ExecuteSqlAsync`.
- L5 là ghi nhận "không cần sửa".

## Bảo mật (lần hai)

Trung bình:
- **M1 (bảo mật)** Web lưu refresh token 7 ngày trong `localStorage["tp.rt"]`: XSS thành chiếm phiên bền. Hướng sửa: cookie `HttpOnly; Secure; SameSite=Strict` cho web, hoặc rút `RefreshTokenDays` web xuống 1 ngày; nếu không đổi thì ghi rõ trong báo cáo là rủi ro đã chấp nhận (ADR 0002/0010).

Thấp:
- **L1** Access token còn dùng được tới 15 phút sau khi khoá tài khoản hoặc đặt lại mật khẩu.
- **L2** `ReadHubAccessTokenFromQuery` nhận token qua query cho mọi đường dẫn `/hubs`, kể cả `negotiate`.
- **L3** Xem bằng cấp qua `window.open` + blob mất `CSP: sandbox`; cần giữ allowlist và thêm test SVG bị từ chối.
- **L4** Rate limiter, presence, bảng trắng, cổng AI nằm trong bộ nhớ tiến trình; chỉ đúng khi một instance (ghi rõ trong ADR 0015/`render.yaml`).
- **L5** Các POST/PUT/DELETE ghi (bằng cấp, hồ sơ, lịch rảnh, huỷ/xác nhận lịch, `DELETE /api/ai/*`) chưa có rate limit riêng.
- **L6** Bộ lọc jailbreak chỉ dựa trên mẫu không dấu; chưa NFKC và bỏ ký tự zero-width.
- **L7** `GET /api/tutors/{id}/busy` công khai trả khoảng bận 31 ngày (chấp nhận hoặc yêu cầu đăng nhập).
- **L8** `POST /api/payments/simulator` không cần đăng nhập; chỉ bật ở Dev/Testing, cần hạn chế khi bật ở demo.
- **L9** Ghi nhận bổ sung, giữ mức Thấp (không có host-header injection).

## Cần backend để UI hiển thị đúng

**Đã làm ở backend (2026-11-15, PR phần B)**; web/mobile chưa dùng các trường này (đang bỏ qua thay vì bịa dữ liệu, xem `docs/ui-upgrade-web.md`, `docs/ui-upgrade-mobile.md`):
1. `nextAvailableAt` (`DateTimeOffset?`) trong `TutorSummaryDto` (tìm kiếm và gợi ý gia sư AI): khung giờ trống gần nhất thật = lịch rảnh hằng tuần trừ buổi đang giữ chỗ (lịch chờ thanh toán còn hạn, chờ gia sư, đã xác nhận; giữ chỗ quá hạn mà job chưa nhả thì không tính), từ "bây giờ + 2 giờ" tới 14 ngày, đủ 60 phút, bắt đầu ở bội số 30 phút theo giờ VN; `null` khi không có. Hai truy vấn gộp cho cả trang (không N+1); tận dụng chỉ mục GiST của ràng buộc loại trừ `ex_booking_sessions_tutor_no_overlap` nên không thêm chỉ mục.
2. `avatarUrl` (`string?`) trong `TutorSummaryDto`, `PublicTutorProfileDto`, `CurrentUserDto`: `null` khi chưa có ảnh (không bịa). Ảnh gia sư công khai ở `GET /api/tutors/{id}/avatar` (theo id hồ sơ, không lộ id người dùng, chỉ gia sư đã duyệt); ảnh tài khoản ở `GET /api/users/{id}/avatar` (cần đăng nhập). Tải/đổi/gỡ chỉ của chính mình: `PUT` và `DELETE /api/users/me/avatar` (không nhận id từ client ⇒ không có IDOR), PNG/JPEG/WebP nhận diện bằng magic bytes, tối đa 2 MB, lưu qua `IFileStorage`; ảnh cũ bị xoá khi đổi. Migration mới `AddUserAvatarKey` (cột `users.avatar_key`, nullable).
3. `tutorId` trong `PaymentDto` (id hồ sơ gia sư của lịch): web có thể bỏ cách vòng tra `GET /api/bookings/{id}` ở nút "Đặt lại".

### Bổ sung phần C (backend, 2026-11-15)

4. `nextAvailableAt` thêm vào `PublicTutorProfileDto` (hồ sơ công khai), dùng lại `TutorNextAvailabilityLoader` của thẻ tìm kiếm (không nhân bản logic).
5. `avatarUrl` thêm vào `counterpart` của hội thoại chat, `counterpartAvatarUrl` trong `BookingSummaryDto`, `studentAvatarUrl`/`tutorAvatarUrl` trong `BookingDto`. Gia sư dùng URL theo id hồ sơ (không lộ id người dùng); học viên dùng `/api/users/{id}/avatar` (cần đăng nhập, id đã có sẵn trong DTO). Chỉ người trong cuộc đọc được các DTO này (người ngoài 404) nên không lộ URL; `null` khi chưa có ảnh.
6. `GET /api/config` thêm `minLeadTimeHours` và `maxAdvanceDays` lấy từ `BookingPolicy` thật. Không có migration.

# Đợt review nhánh hoan-thien-do-an (2026-11-23)

Review mã + kiểm toán bảo mật toàn nhánh; mỗi mục đã được xác minh lại bằng đọc mã trước khi sửa. Trạng thái: **đã sửa** (có test), **chấp nhận** (rủi ro ghi nhận, không sửa).

| # | Mức | Nội dung | Trạng thái | Ghi chú |
|---|---|---|---|---|
| R1 | Trung bình | Liên kết Google đổi security stamp nhưng không xoá đệm `sst` | **Đã sửa** | `GoogleLoginCommandHandler` gọi `IAccessTokenInvalidator.Invalidate` sau commit. Test: `PreAccountTakeoverTests.GoogleLinking_ClearsRevocationCache_...` (stamp cũ bị từ chối NGAY, token mới 200 NGAY), unit test handler. Ghi chú trung thực: tài khoản chưa xác nhận email không đăng nhập được nên token cũ gần như không tồn tại; kịch bản "token mới bị 401 ≤ 30 s" cần đệm đã nóng bằng stamp cũ. Vẫn sửa vì rẻ và đúng. |
| R2 | Trung bình | SignalR đang mở không bị cắt khi khoá/đặt lại mật khẩu | **Chấp nhận** (không sửa) | Không có registry `HubCallerContext`; `IPresenceTracker` chỉ giữ `connectionId`, `IHubContext` không đóng kết nối theo người dùng. Làm đúng cần hạ tầng mới (registry hoặc `IHubFilter`). Ghi vào ADR 0017 kèm backlog (`IHubFilter` kiểm stamp mỗi lệnh gọi hub). Kết nối mới bị từ chối ngay. |
| R3 | Trung bình | Mất lượt coupon khi gia sư từ chối / hết hạn chờ xác nhận | **Đã sửa** | Trả lượt khi hoàn 100% do gia sư từ chối hoặc hết hạn chờ xác nhận; giữ lượt khi học viên tự huỷ lịch đã trả. ADR 0016 (mục điều chỉnh 1). Test: `TutorRejectsPaidBooking_...ReleasesRedemption`, `PaidBookingExpiresUnconfirmed_...`, `StudentCancelsPaidBooking_KeepsRedemption`, `TutorRejectsPaidBooking_FreesLastRedemptionForSomeoneElse`; integrity sổ cái vẫn sạch. Huỷ lịch đã xác nhận bởi gia sư/khiếu nại: giữ hành vi cũ (có thể đã học một phần). |
| R4 | Thấp | Cày XP Quiz Battle | **Đã sửa** | Tối đa 5 trận có XP/người/ngày (giờ VN) và 2 trận có XP/cặp/ngày, cấu hình `Gamification:QuizBattle:*`; trận vẫn lưu và vào bảng xếp hạng. ADR 0018. Test `QuizBattleXpCapTests`. Race hai trận kết thúc đồng thời có thể vượt trần 1 lượt (chấp nhận). |
| R5 | Thấp | Quiz Battle: (a) `ExpireStale` không đóng `Room`; (b) race `MaxOpenMatchesPerUser` | **Đã sửa** | (a) `QuizBattleEngine.CloseExpiredAsync` đóng phòng và phát `MatchFinished` Abandoned/Expired; (b) advisory lock theo người chơi + kiểm lại trong giao dịch (`IQuizBattleUserLock`). Test: `StaleWaitingRoom_IsClosedInEngine_...`, `Create_ConcurrentRequests_NeverExceedOpenMatchLimit`. Không migration. |
| R6 | Thấp | Dò mã coupon qua `POST /api/bookings`, mã quá ngắn | **Đã sửa** | `CodeMinLength` 3→6; đặt lịch gộp không tồn tại/đã tắt/chưa tới hạn/hết hạn thành `coupon.not_found`; trần 10 lần thử/phút/người cho yêu cầu có mã (`coupon.rate_limited`, 429). `/api/coupons/validate` giữ lý do chi tiết. Tồn dư: `min_order_not_met`/`exhausted`/`user_limit_reached` vẫn lộ sự tồn tại của mã (cần cho UX), được giảm nhẹ bởi mã ≥ 6 ký tự và trần thử. ADR 0016 (mục 2). |
| R7 | Thấp | Giữ lượt coupon bị lạm dụng | **Đã sửa** | Tối đa 1 lịch có mã chưa thanh toán/học viên cùng lúc (`coupon.pending_payment_exists`, 409). ADR 0016 (mục 3). Test `SecondUnpaidBookingWithCoupon_IsRejected_UntilFirstIsPaid`. |
| R8 | Thấp | `Cache-Control: no-store` cho nhóm riêng tư mới | **Đã sửa** | Thêm `/api/assignments`, `/api/gamification`, `/api/coupons`, `/api/quiz-battle`, `/api/devices` và **cả tiền tố `/api/admin`** (phủ mọi nhóm admin hiện có và sẽ thêm). Không đặt cho `/api/blog`, `/api/config`, `/api/tutors`, `/api/catalog` (test `PublicPaths_DoNotGetNoStore`). |
| R9a | Thấp | AI chấm bài do học viên tự gọi | **Chấp nhận** | Học viên có thể thử prompt injection nhiều lần tới khi điểm AI cao. Điểm AI **không** ảnh hưởng XP, tiền hay xếp hạng, chỉ để tham khảo; gia sư chấm cuối. Giới hạn bởi rate limit AI. |
| R9b | Thấp | CSP `img-src https:` làm yếu phòng thủ khi XSS | **Chấp nhận** (ghi ADR 0017, không sửa web) | Refresh token ở `localStorage` ở chế độ mặc định ⇒ XSS + rò qua URL ảnh lấy được phiên. Đề xuất: chế độ cookie HttpOnly hoặc giới hạn host ảnh. |
| R9c | Thấp | Cookie refresh cross-site | **Đã ghi tài liệu** | `docs/DEPLOY-CHECKLIST.md` mục 14: Pages ↔ onrender là cross-site ⇒ phải `SameSite=None; Secure`; `Lax` không gửi cookie trong XHR. |

Migration: **không có** (mọi thay đổi ở mã; ràng buộc mã coupon chỉ ở tầng miền, không có CHECK trong DB).
