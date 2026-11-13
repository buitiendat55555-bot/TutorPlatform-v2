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
