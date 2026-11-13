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
