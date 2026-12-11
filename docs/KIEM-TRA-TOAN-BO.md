# Kiểm tra toàn bộ hệ thống (Đợt 9)

Ngày 2026-12-06, nhánh `feat/lop-hoc-tuong-tac` (so với `origin/main`: 84 commit, 659 tệp, ~65k dòng thêm).
Không merge/push `main`, không deploy, không đụng Neon/Render/Cloudflare. Bản cloud chỉ được **gọi thử bằng HTTP GET** các
trang/API công khai, không đăng nhập, không ghi dữ liệu.

Mức độ: **nghiêm trọng** (lộ/sửa được dữ liệu người khác, mất tiền, sập dịch vụ) · **trung bình** (sai nghiệp vụ thấy được,
cần điều kiện cụ thể) · **nhỏ** (phòng thủ thêm, trải nghiệm). Cột "Trên main" cho biết lỗi có ở bản đang chạy trên cloud không.

## 1. Cách kiểm

| Phần | Cách làm |
|---|---|
| Bảo mật | `/security-review` (agent `security-auditor`) trên diff nhánh: phân quyền API/IDOR, hub SignalR, upload ảnh/âm thanh, bí mật trong mã/log/APK, CORS, cờ demo; chỉ báo lỗi tin cậy ≥ 8/10 |
| Lỗi logic | `/code-review high` trên toàn bộ thay đổi của nhánh (đọc từng dòng phần lớp học, lớp nhóm, tập trung, kiểm tra nhanh, lời giảng, bài ôn, tự tóm tắt, app gọi nhóm) |
| Trường hợp biên | đọc mã + test: người thứ 6 vào lớp nhóm, 2 thiết bị cùng tài khoản, mất mạng giữa buổi, hết giờ buổi, Ollama tắt/chậm, dữ liệu rỗng |
| Hiệu năng | rà index bảng mới, truy vấn trong vòng lặp (N+1), gọi chặn luồng (`.Result/.Wait`), giới hạn đồng thời AI/Whisper, vòng đời stream/renderer WebRTC trên app |
| Bản cloud | `curl` GET: `/health`, `/health/ready`, `/api/tutors`, `/api/catalog/subjects`, `/api/blog`, `/openapi/v1.json`, `/scalar`, API cần đăng nhập, CORS với origin lạ, header bảo mật của web |

## 2. Lỗi tìm được và trạng thái

| # | Mức | Vị trí | Mô tả | Cách tái hiện | Trên main | Trạng thái |
|---|---|---|---|---|---|---|
| 1 | Trung bình | `backend/src/TutorPlatform.Application/GroupClasses/GroupClasses.cs:500` | Học viên vào phòng lớp nhóm (mở 15 phút trước giờ) rồi **huỷ chỗ** vẫn ở lại phòng (nhận bảng trắng, lời giảng, quiz); chỗ trống được người khác đặt ⇒ phòng có **5 học viên** (vượt giới hạn 4, đúng ca "người thứ 6 vào lớp") | Lớp sức chứa 2, An + Bình đặt chỗ; An vào phòng; An `DELETE /api/group-classes/{id}/enroll` ⇒ 200; Cường đặt chỗ ⇒ 200; phòng có 3 học viên | Không (lớp nhóm chỉ có trên nhánh) | **Đã sửa**: đang trong phòng ⇒ 409 `group_class.in_room`. Test `Leave_WhileInRoom_Is409_SeatNotFreed_NoFifthStudent_AfterLeavingRoom_Ok` |
| 2 | Trung bình | `backend/src/TutorPlatform.Application/GroupClasses/GroupClasses.cs:395` | Đặt chỗ lớp nhóm kiểm trùng lịch học viên **không khoá** ⇒ đặt song song ở hai lớp trùng giờ (hai gia sư) hoặc chạy đua với lịch 1-1 đều lọt | Gửi đồng thời 2 `POST …/enroll` của cùng học viên tới 2 lớp 19:00–20:00 | Không | **Đã sửa**: kiểm + lưu trong giao dịch với `pg_advisory_xact_lock` (cùng khoá đặt lịch 1-1). Test `Enroll_TwoOverlappingClasses_Concurrently_OnlyOneSucceeds` |
| 3 | Trung bình | `backend/src/TutorPlatform.Application/Ai/Study/AutoSummarizeLectures.cs:41` | Tự tóm tắt lấy 2 buổi cũ nhất (SQL `Take(2)`) rồi mới sinh: hai buổi lỗi mãi (hết hạn mức, model trả sai) hoặc lớp nhóm đã tóm tắt đủ chiếm hết lượt ⇒ buổi sau **không bao giờ được tóm tắt** trong cửa sổ 1 ngày | 3 buổi trong ngày có lời giảng; model trả sai cho 2 buổi sớm nhất ⇒ buổi thứ ba không có tóm tắt | Không | **Đã sửa**: duyệt mọi ứng viên tới khi đủ 2 bản, tối đa 4 lần thử/lượt, ca lỗi lùi 30 phút (`AutoSummaryBackoff`). Test `AutoSummary_FailingEarlierSessions_DoNotBlockLaterOnes_AndBackOff` |
| 4 | Trung bình | `backend/src/TutorPlatform.Application/Ai/Study/GenerateSessionReview.cs:274` | Bài ôn lấy tóm tắt **mới nhất** tạo sau giờ kết thúc: lịch định kỳ (cùng booking) hoặc lớp nhóm trùng tên ⇒ ôn tuần 1 dùng nhầm tóm tắt tuần 2 | Booking 2 tuần, mỗi tuần có tóm tắt; tạo bài ôn tuần 1 ⇒ prompt chứa "Tuần 2" | Không | **Đã sửa**: bản sớm nhất trong [giờ kết thúc, +1 ngày]. Test `Recurring_ReviewOfWeek1_UsesWeek1Summary_NotTheNewerWeek2One`. Giới hạn: hai lớp nhóm trùng tên cùng học viên kết thúc cách nhau < 1 ngày mà lớp sau tóm tắt xong trước lớp trước thì vẫn có thể nhầm (cần cột phòng trên `StudyItem` ⇒ migration, để sau) |
| 5 | Trung bình | `mobile/lib/features/classroom/domain/group_call_controller.dart:128` | `setPeers` gọi chồng nhau (2 người rời gần như cùng lúc) ⇒ `_peers.remove(id)!` ném lỗi, phiên video của người khác bị bỏ dở | Lớp 4 học viên, 2 người rời trong vài ms | Không | **Đã sửa**: xếp hàng các lần gọi. Widget test đỏ với mã cũ, xanh với mã mới |
| 6 | Trung bình | `backend/src/TutorPlatform.Application/Classroom/LiveQuizCommands.cs:209` | Kiểm tra nhanh: `store.Start` trước khi lưu; lưu CSDL lỗi ⇒ lượt quiz ẩn còn chạy ~83 giây, gia sư bấm lại bị 409, học viên không thấy gì; hạn mức không hoàn | CSDL lỗi lúc lưu sau khi AI soạn xong | Không | **Đã sửa**: lưu lỗi ⇒ `Abort` lượt + hoàn hạn mức. Unit test `Store_Abort_RemovesOnlyThatRun_SoTutorCanRetryAtOnce` |
| 7 | Nhỏ | `backend/src/TutorPlatform.Application/Classroom/LiveQuizCommands.cs:294` | Trả lời kiểm tra nhanh dùng chung giới hạn tần suất với thả cảm xúc (3/giây) ⇒ bấm cảm xúc xong trả lời bị 429 | Thả 3 cảm xúc rồi trả lời trong cùng giây | Không | **Đã sửa**: nhóm `LiveQuiz` riêng 5/giây. Unit test |
| 8 | Nhỏ | `backend/src/TutorPlatform.Application/Ai/Study/SessionReviewJobs.cs:402` | Bài ôn nền sập do lỗi CSDL ⇒ lưu thông báo lỗi trên chính DbContext hỏng ⇒ học viên không được báo | Lỗi ràng buộc khi lưu thẻ | Không | **Đã sửa**: worker báo lỗi trong scope DI mới. Test `UnexpectedCrash_JobFailed_AndFailureNotificationSavedFromFreshScope` |
| 9 | Nhỏ | `mobile/lib/features/home_widget/presentation/home_widget_sync.dart:67` | `MainActivity` exported nhận intent widget từ app khác ⇒ mở được route bất kỳ bắt đầu bằng `/` (vẫn qua kiểm đăng nhập/vai trò của router) | App khác gửi intent `…home_widget.action.LAUNCH` với `route=/quan-tri/...` | Không | **Đã sửa**: chỉ nhận 2 route lịch học. Unit test `widgetRouteOf` |
| 10 | Nhỏ | `backend/tests/TutorPlatform.IntegrationTests/QuizBattle/QuizBattleHubTests.cs:608` | Test chập chờn trên CI: token 15 phút hết hạn khi tiến đồng hồ 16 phút, hub bật `CloseOnAuthenticationExpiration` (`RealtimeServiceCollectionExtensions.cs:67`) nên đôi khi đóng kết nối trước sự kiện cần chờ | CI run 47545939677 | **Có** (chỉ là test) | **Đã sửa** (Đợt 8): nối hub bằng token 1 giờ |
| 11 | Nhỏ | `backend/src/TutorPlatform.Application/Ai/Study/StudyRepair.cs:22` | Chế độ demo nhanh 3B: model lặp thẻ và gộp 4 lựa chọn vào một chuỗi ⇒ bài ôn bị loại cả bộ (0/10) | Eval `dot8-bai-on-3b` | Không | **Đã sửa** (Đợt 8): 8/10. Còn lại: đáp án đúng của câu được tách do model chọn, chỉ luật Δ được máy kiểm |
| 12 | Nhỏ | `backend/src/TutorPlatform.Application/Classroom/ClassroomRoomCommands.cs:41` | Sau khi vào phòng, tư cách thành viên không được kiểm lại với CSDL (chỉ kiểm phòng còn mở). Ca huỷ chỗ đã chặn ở #1; còn lại: gia sư huỷ lớp ⇒ `IsAvailableAsync` đã chặn | — | Không | Ghi lại, không cần sửa thêm |
| 13 | Nhỏ | `backend/src/TutorPlatform.Application/Classroom/LiveQuizCommands.cs:267` | `AnswerLiveQuiz` không đối chiếu người trả lời với danh sách học viên chụp lúc bắt đầu quiz | Chỉ xảy ra nếu có học viên vào phòng sau khi quiz bắt đầu mà không có trong danh sách — lớp đã bắt đầu thì không đặt chỗ thêm được | Không | **Đợt 10: không phải lỗi** — `LiveQuizRun.Answer` (`LiveQuiz.cs:200`) đã từ chối người ngoài danh sách chụp lúc bắt đầu (`NoQuiz` ⇒ 404), có unit test `LiveQuizTests.cs:72`; ghi chú Đợt 9 chỉ nhìn handler |
| 14 | Nhỏ | `backend/src/TutorPlatform.Application/Classroom/ClassroomAccess.cs:224` | Phân biệt phòng 1-1/lớp nhóm bằng `BookingSessionId == id \|\| GroupClassId == id`, dựa vào UUID v7 không trùng giữa hai bảng | — (UUID không trùng trong thực tế) | Không | Ghi lại; nên dùng `ClassroomRoomRef` có loại phòng. Đợt 10: không sửa — đổi kiểu khoá phòng chạm mọi hub/handler lớp học, rủi ro lớn hơn lợi ích khi UUID v7 không trùng |
| 15 | Nhỏ | `backend/src/TutorPlatform.Application/Classroom/Lecture.cs:396` | `LectureExcerpts.SinceAsync`, `SessionSourceCollector.CollectGroupClassAsync` không tự kiểm quyền (dựa vào người gọi đã kiểm, có ghi chú) | — | Không | Ghi lại. Đợt 10: không sửa — cả hai hàm chỉ được gọi sau `ClassroomAccess`/kiểm chủ buổi; thêm kiểm lần hai cần đổi chữ ký nhiều nơi |
| 16 | Nhỏ | `infra/docker-compose.yml:105` | `demo-local.sh --lan` mở API demo (tài khoản demo, cổng thanh toán giả lập) ra cả mạng LAN | Máy khác cùng Wi-Fi gọi `http://<IP>:5081` | Không (chỉ stack demo local) | **Đợt 10**: `demo-local.sh --lan` in cảnh báo rõ khi bật; chỉ dùng `--lan` ở mạng tin cậy (đã ghi trong kịch bản demo) |
| 17 | Nhỏ | `backend/src/TutorPlatform.Application/Ai/Study/SessionReviewJobs.cs:54` | Hàng đợi bài ôn nền nằm trong bộ nhớ: khởi động lại API mất việc đang chạy | Restart API khi đang soạn | Không | **Đợt 10 (giảm tác động)**: app gặp 404 `ai.review_job_not_found` thì dừng hỏi ngay và báo "Máy chủ vừa khởi động lại… bấm Tạo bài ôn để soạn lại" (trước: thử 5 lần rồi báo chung chung). Unit test. Hàng đợi vẫn trong bộ nhớ (một instance) |
| 18 | Nhỏ | Render Free | `/health` lần đầu mất **51 giây** (dịch vụ ngủ, khởi động lạnh) | GET sau một lúc không dùng | **Có** | Không thuộc mã; trước giờ demo cloud gọi `/health` để đánh thức |

Không có lỗi mức **nghiêm trọng**.

## 3. Chi tiết theo phần

### 3.1. Bảo mật
- `/security-review`: **không có lỗ hổng mức cao/trung bình đạt độ tin cậy ≥ 8/10**. Các phần đã kiểm là ổn:
  - Mọi nhóm endpoint mới có `RequireAuthorization` + policy (`AiUser`, `Student`, `Tutor`, `GroupClassUser`); có fallback policy bắt đăng nhập.
  - IDOR: lời giảng, bài ôn/việc nền (lọc theo `Plan.UserId`, id GUID ⇒ người khác 404), phiên tập trung (`UserId == currentUser`), lớp nhóm (huỷ lớp chỉ gia sư của lớp, danh sách học viên chỉ gia sư thấy).
  - Hub: mọi phương thức mới qua `ClassroomRoomGuard` (userId lấy từ kết nối đã vào phòng, không tin payload); thao tác của gia sư (giải lao, ghi lời giảng, kiểm tra nhanh, hạ tay người khác) kiểm ở máy chủ; tín hiệu WebRTC có `toUserId` chỉ tới kết nối giữ video của người cùng phòng, người gửi gắn từ máy chủ (không mạo danh được).
  - Upload: ảnh đề bài kiểm magic bytes + giới hạn dung lượng, chỉ nằm trong bộ nhớ (không lưu đĩa, không có tên tệp ⇒ không path traversal); âm thanh lời giảng tương tự; log chỉ ghi id + mã lỗi.
  - Không có bí mật trong mã/diff/APK; cleartext HTTP chỉ bật ở bản debug; CORS không đổi; cờ demo (`Focus:DemoMode`) làm API **không khởi động** ở Production; `FastDemo` chỉ đổi model.
- Rate limit các API gọi AI: `AiGeneratePolicy`/`AiChat` theo người dùng + hạn mức ngày + cổng đồng thời (`AiConcurrencyGate`, mặc định 1); bài ôn nền thêm giới hạn 2 việc/học viên, 20 việc toàn hệ thống.

### 3.2. Lỗi logic
`/code-review high`: 6 lỗi "important" + 2 "nit" ⇒ mục 2–8 ở bảng trên (đều đã sửa, có test). Rà thêm các luồng chính
(đăng ký/đăng nhập, tìm gia sư, đặt lịch, thanh toán VNPay, chat, thông báo): phần lớn mã của các luồng này **không đổi trên
nhánh** so với `main` và đã qua kiểm ở GĐ8; toàn bộ test tích hợp các luồng đó xanh (mục 4).

### 3.3. Trường hợp biên
| Ca | Kết quả |
|---|---|
| Người thứ 6 vào lớp nhóm | Đặt chỗ thứ 5 ⇒ 409 `group_class.full` (khoá `xmin`, test chạy đua 4 người tranh chỗ cuối); đường vòng "vào phòng rồi huỷ chỗ" ⇒ lỗi #1, **đã sửa** |
| 2 thiết bị cùng tài khoản | 1-1: một kết nối giữ video (Đợt 0); lớp nhóm: tín hiệu chỉ tới kết nối giữ video; huỷ chỗ từ máy kia khi máy này đang trong phòng ⇒ 409 (#1) |
| Mất mạng giữa buổi | App: hub `withAutomaticReconnect`, tự `JoinSession` lại sau mỗi lần nối lại (kết nối mới); bài ôn nền: mở lại màn thì nối tiếp việc đang chạy |
| Ollama tắt / chậm | Kiểm trước khi xếp hàng ⇒ 503; tắt giữa chừng ⇒ việc `Failed` + thông báo "có thể thử lại"; quá thời gian ⇒ lỗi có mã, hoàn hạn mức (test `Send_ModelTimeout…`, `AiFails_JobFailed…`) |
| Hết giờ buổi học | Hành động trong phòng sau `JoinUntil` ⇒ `OutsideWindow`; phòng quá giờ được dọn + lưu ảnh bảng trắng |
| Dữ liệu rỗng | Buổi chưa có lời giảng ⇒ 400 `ai.review_no_lecture`; chưa từng tạo bài ôn ⇒ 404; lớp nhóm không còn học viên ⇒ tự tóm tắt bỏ qua |

### 3.4. Hiệu năng
- Bảng mới (`lecture_segments`, `group_classes`, `group_class_enrollments`, `focus_sessions`) có index theo đúng truy vấn (phòng + thời gian, người dùng + thời gian, khoá duy nhất lớp–học viên).
- Không có truy vấn trong vòng lặp ở mã chạy thật (chỉ seeder); không có `.Result/.Wait()`; AI qua `AiConcurrencyGate`; Whisper giới hạn đồng thời (`MaxConcurrent = 1`); bài ôn chạy nền, không chặn request.
- App: rời lớp ⇒ đóng từng phiên peer, dừng track camera/micro, `dispose` renderer (`webrtc_adapters.dart`, `group_call_controller.dart`); không thấy rò stream.

### 3.5. Bản main đang chạy trên cloud
GET thử (không đăng nhập): `/health` 200 (khởi động lạnh 51 s), `/health/ready` 200, `/api/tutors` 200 (không lộ email/SĐT),
`/api/catalog/subjects` 200, `/api/blog` 200; `/openapi/v1.json`, `/scalar`, `/api/config/public`, API AI, cổng thanh toán
giả lập ⇒ 401. CORS: origin lạ không nhận `Access-Control-Allow-Origin`. Web Cloudflare Pages có CSP chặt, HSTS,
`X-Frame-Options: DENY`, `nosniff`.
Trong các lỗi ở mục 2, chỉ **#10** (test chập chờn) và **#18** (khởi động lạnh) có trên `main`; mọi lỗi nghiệp vụ còn lại nằm
ở tính năng chỉ có trên nhánh ⇒ **bản demo cloud hiện tại không bị ảnh hưởng**. Không có việc nào cần đụng production/Neon
từ đợt rà này; việc cũ còn treo: migration `AddFocusSessions` chưa áp Neon (khi gộp main, theo `docs/KE-HOACH-GOP-MAIN.md`).
Giới hạn: `/security-review` và `/code-review` chỉ đọc **diff của nhánh**; mã chỉ có trên `main` không được đọc lại từng dòng
lần này (đã qua checklist `security-auditor` ở GĐ8).

### 3.6. Đợt 10: rà từng dòng phần mã chỉ có trên `main`

Đợt 9 mới đọc diff của nhánh. Đợt 10 cho một subagent `code-reviewer` (chỉ đọc) đọc lại các luồng có từ trước: thanh toán/IPN, ví escrow, giải ngân, hoàn tiền, rút tiền, đặt lịch, xác thực/refresh token, đăng nhập Google, chat, thông báo, mã giảm
giá, tài chính admin, phân quyền endpoint và các màn tương ứng trên app. Không có lỗi nghiêm trọng về tiền, IDOR hay thiếu
`RequireAuthorization`. Bốn mục tìm được:

| # | Mức | Vị trí | Mô tả | Trạng thái |
|---|---|---|---|---|
| M1 | Trung bình | `Chat/Messages.cs` (SendMessage), `chat_thread_controller.dart` | `clientMessageId` không được lưu ⇒ rớt mạng đúng lúc server đã lưu, người dùng bấm "Gửi lại" thì đối phương nhận **hai tin**; tin có tệp còn bị báo nhầm `chat.invalid_attachment` dù đã tới | **Đã sửa**: migration `AddMessageClientId` (cột + unique một phần theo hội thoại, người gửi); handler gặp mã đã có thì trả đúng tin cũ, hai lần gửi song song thì bên thua nhận tin của bên thắng; lịch sử trả `clientMessageId`, app tải lại/nhận qua hub thì bỏ bong bóng lỗi của tin đã tới. Test: unit `Resend_WithSameClientId_…`, tích hợp `Resend_WithSameClientMessageId_…`, `ParallelResends_…`, mobile `tin báo lỗi nhưng máy chủ đã lưu…` |
| M2 | Nhỏ | `Coupons/CouponRedeemer.cs` | Đếm "lịch có mã chưa thanh toán" tính cả lịch đã quá 15 phút giữ chỗ mà job chưa kịp chuyển `Expired` ⇒ đặt lại ngay bị báo nhầm `coupon.pending_payment_exists` (tối đa ~5 phút) | **Đã sửa**: bỏ lịch quá `PaymentTimeout` như `CreateBooking.PendingLimitErrorAsync`. Test tích hợp `FirstUnpaidBookingPastPaymentTimeout_…` |
| M3 | Nhỏ | `Auth/ForgotPassword/ForgotPasswordCommand.cs` | Email có tồn tại thì chờ gửi mail rồi mới trả 202 ⇒ đo thời gian phản hồi đoán được email có đăng ký | Ghi lại: cần hàng đợi gửi mail nền (đổi hạ tầng email); endpoint đã có rate limit nên khó dò hàng loạt |
| M4 | Nhỏ | `notifications_controller.dart` | Bấm thông báo lúc mất mạng: máy hiện "đã đọc", server vẫn "chưa đọc" ⇒ tải lại thì hiện lại | Ghi lại: hành vi cố ý (comment trong mã), không mất dữ liệu |

Nghi vấn chưa xác minh: WebView thanh toán chỉ cho phép miền VNPay và API ⇒ trang OTP/3-D Secure của ngân hàng thật (khác
miền) có thể bị chặn. Sandbox NCB nằm trong miền VNPay nên demo không ảnh hưởng; cần một giao dịch sandbox qua ngân hàng khác để
kết luận.

## 4. Kết quả kiểm thử sau khi sửa
Xem `docs/BAO-CAO-DOT-9.md`.
